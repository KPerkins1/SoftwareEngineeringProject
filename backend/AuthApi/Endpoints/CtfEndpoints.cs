using System.Security.Claims;
using AuthApi.Data;
using AuthApi.Models;
using AuthApi.Models.Entities;
using AuthApi.Services;
using Microsoft.EntityFrameworkCore;

namespace AuthApi.Endpoints;

public static class CtfEndpoints
{
    public static void MapCtfEndpoints(this WebApplication app)
    {
        app.MapGet("/api/ctfs", (ClaimsPrincipal principal, CtfStore store) => Results.Ok(store.GetAll()
            .OrderByDescending(ctf => ctf.CreatedAt)
            .Select(ctf => ToResponse(ctf, principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty))))
            .RequireAuthorization();

        app.MapPost("/api/ctfs", async (
            CreateCtfRequest request,
            ClaimsPrincipal principal,
            CtfStore store,
            ApplicationDbContext db,
            CancellationToken cancellationToken) =>
        {
            var name = request.Name?.Trim();
            var description = request.Description?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(name) || name.Length > 100 || description.Length > 1000)
            {
                return Results.BadRequest(new { message = "A name up to 100 characters is required; descriptions may be up to 1,000 characters." });
            }

            var ctf = new CtfEvent(Guid.NewGuid(), name, description, DateTimeOffset.UtcNow);
            var startsAt = DateTime.UtcNow;
            db.Events.Add(new Event
            {
                Id = ctf.Id,
                Name = name,
                StartsAt = startsAt,
                EndsAt = DateTime.MaxValue,
                Status = "active"
            });
            await db.SaveChangesAsync(cancellationToken);
            store.Add(ctf);
            return Results.Created($"/api/ctfs/{ctf.Id}", ToResponse(ctf, principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty));
        }).RequireAuthorization("CtfManagers");

        // Update the event details but leave its puzzles and files alone.
        app.MapPut("/api/ctfs/{id:guid}", async (
            Guid id,
            CreateCtfRequest request,
            ClaimsPrincipal principal,
            CtfStore store,
            ApplicationDbContext db,
            CancellationToken cancellationToken) =>
        {
            if (!store.TryGetCtf(id, out var ctf) || ctf is null)
            {
                return Results.NotFound(new { message = "CTF not found." });
            }

            var name = request.Name?.Trim();
            var description = request.Description?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(name) || name.Length > 100 || description.Length > 1000)
            {
                return Results.BadRequest(new { message = "A name up to 100 characters is required; descriptions may be up to 1,000 characters." });
            }

            var persistedEvent = await db.Events.FindAsync([id], cancellationToken);
            if (persistedEvent is null)
            {
                return Results.NotFound(new { message = "CTF not found." });
            }

            persistedEvent.Name = name;
            await db.SaveChangesAsync(cancellationToken);
            ctf.Name = name;
            ctf.Description = description;
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            return Results.Ok(ToResponse(ctf, userId));
        }).RequireAuthorization("CtfManagers");

        // Deleting an event also deletes its child puzzles and uploaded files.
        app.MapDelete("/api/ctfs/{id:guid}", async (
            Guid id,
            CtfStore store,
            ApplicationDbContext db,
            CancellationToken cancellationToken) =>
        {
            if (!store.TryGetCtf(id, out var ctf) || ctf is null)
            {
                return Results.NotFound(new { message = "CTF not found." });
            }

            var persistedEvent = await db.Events.FindAsync([id], cancellationToken);
            if (persistedEvent is not null)
            {
                db.Events.Remove(persistedEvent);
                await db.SaveChangesAsync(cancellationToken);
            }

            store.DeleteCtf(id);
            return Results.NoContent();
        })
            .RequireAuthorization("CtfManagers");

        app.MapPost("/api/ctfs/{id:guid}/challenges", async (
            Guid id,
            HttpRequest request,
            ClaimsPrincipal principal,
            CtfStore store,
            ApplicationDbContext db,
            CancellationToken cancellationToken) =>
        {
            if (!store.TryGetCtf(id, out var ctf) || ctf is null)
            {
                return Results.NotFound(new { message = "CTF not found." });
            }

            if (!request.HasFormContentType)
            {
                return Results.BadRequest(new { message = "Submit a multipart form with a file field." });
            }

            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(userId, out var authorId)
                || !await db.Users.AnyAsync(user => user.Id == authorId, cancellationToken)
                || !await db.Events.AnyAsync(ctfEvent => ctfEvent.Id == id, cancellationToken))
            {
                return Results.Unauthorized();
            }

            var form = await request.ReadFormAsync(cancellationToken);
            var name = form["name"].ToString().Trim();
            var description = form["description"].ToString().Trim();
            var flag = form["flag"].ToString().Trim();
            var pointsValue = form["points"].ToString();
            var file = form.Files.GetFile("file");
            if (string.IsNullOrWhiteSpace(name) || name.Length > 100
                || string.IsNullOrWhiteSpace(description) || description.Length > 4000
                || string.IsNullOrWhiteSpace(flag) || flag.Length > 200
                || !int.TryParse(pointsValue, out var points) || points is < 1 or > 10000)
            {
                return Results.BadRequest(new { message = "Provide a puzzle name, prompt, flag, and points from 1 to 10,000." });
            }
            if (file is not null && (file.Length == 0 || file.Length > CtfStore.MaxUploadSize))
            {
                return Results.BadRequest(new { message = "Puzzle files must be non-empty and 25 MB or smaller." });
            }

            var challengeId = Guid.NewGuid();
            PuzzleFile? puzzleFile = null;
            if (file is not null)
            {
                var fileName = Path.GetFileName(file.FileName);
                if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > 255)
                {
                    return Results.BadRequest(new { message = "The file name must be between 1 and 255 characters." });
                }

                var extension = Path.GetExtension(fileName);
                if (extension.Length > 12 || extension.Skip(1).Any(character => !char.IsAsciiLetterOrDigit(character)))
                {
                    extension = string.Empty;
                }

                var storedFileName = $"{Guid.NewGuid():N}{extension}";
                var directory = store.GetChallengeDirectory(id, challengeId);
                Directory.CreateDirectory(directory);
                await using (var stream = File.Create(Path.Combine(directory, storedFileName)))
                {
                    await file.CopyToAsync(stream, cancellationToken);
                }
                puzzleFile = new PuzzleFile(fileName, file.Length, storedFileName);
            }

            var challenge = new CtfChallenge(challengeId, name, description, flag, points, puzzleFile, DateTimeOffset.UtcNow);
            db.Challenges.Add(new Challenge
            {
                Id = challenge.Id,
                EventId = id,
                AuthorId = authorId,
                Title = name,
                Description = description,
                Category = "General",
                Difficulty = "Unspecified",
                Points = points,
                FlagHash = CtfScoreService.HashFlag(flag),
                IsActive = true,
                CreatedAt = challenge.CreatedAt.UtcDateTime
            });
            var challengeSaved = false;
            try
            {
                await db.SaveChangesAsync(cancellationToken);
                challengeSaved = true;
            }
            finally
            {
                if (!challengeSaved)
                {
                    var directory = store.GetChallengeDirectory(id, challenge.Id);
                    if (Directory.Exists(directory))
                    {
                        Directory.Delete(directory, recursive: true);
                    }
                }
            }

            ctf.Challenges[challenge.Id] = challenge;
            return Results.Created($"/api/ctfs/{id}/challenges/{challenge.Id}", ToChallengeResponse(challenge, userId!));
        }).RequireAuthorization("CtfManagers");

        // Update puzzle details and optionally replace or remove its attached file.
        app.MapPut("/api/ctfs/{ctfId:guid}/challenges/{challengeId:guid}", async (
            Guid ctfId,
            Guid challengeId,
            HttpRequest request,
            ClaimsPrincipal principal,
            CtfStore store,
            ApplicationDbContext db,
            CancellationToken cancellationToken) =>
        {
            if (!store.TryGetCtf(ctfId, out var ctf)
                || ctf is null
                || !ctf.Challenges.TryGetValue(challengeId, out var challenge))
            {
                return Results.NotFound(new { message = "Puzzle not found." });
            }
            var persistedChallenge = await db.Challenges.FindAsync([challengeId], cancellationToken);
            if (persistedChallenge is null)
            {
                return Results.NotFound(new { message = "Puzzle not found." });
            }
            if (!request.HasFormContentType)
            {
                return Results.BadRequest(new { message = "Submit puzzle changes as multipart form data." });
            }

            var form = await request.ReadFormAsync(cancellationToken);
            var name = form["name"].ToString().Trim();
            var description = form["description"].ToString().Trim();
            var newFlag = form["flag"].ToString().Trim();
            var pointsValue = form["points"].ToString();
            var removeFile = string.Equals(form["removeFile"], "true", StringComparison.OrdinalIgnoreCase);
            var file = form.Files.GetFile("file");
            if (string.IsNullOrWhiteSpace(name) || name.Length > 100
                || string.IsNullOrWhiteSpace(description) || description.Length > 4000
                || newFlag.Length > 200
                || !int.TryParse(pointsValue, out var points) || points is < 1 or > 10000)
            {
                return Results.BadRequest(new { message = "Provide a puzzle name, prompt, and points from 1 to 10,000." });
            }
            if (file is not null && (file.Length == 0 || file.Length > CtfStore.MaxUploadSize))
            {
                return Results.BadRequest(new { message = "Puzzle files must be non-empty and 25 MB or smaller." });
            }

            // Keep the old file unless the organizer uploads a replacement or checks removeFile.
            PuzzleFile? replacementFile = challenge.File;
            if (file is not null)
            {
                var fileName = Path.GetFileName(file.FileName);
                if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > 255)
                {
                    return Results.BadRequest(new { message = "The file name must be between 1 and 255 characters." });
                }

                var extension = Path.GetExtension(fileName);
                if (extension.Length > 12 || extension.Skip(1).Any(character => !char.IsAsciiLetterOrDigit(character)))
                {
                    extension = string.Empty;
                }

                var storedFileName = $"{Guid.NewGuid():N}{extension}";
                var directory = store.GetChallengeDirectory(ctfId, challengeId);
                Directory.CreateDirectory(directory);
                await using (var stream = File.Create(Path.Combine(directory, storedFileName)))
                {
                    await file.CopyToAsync(stream, cancellationToken);
                }
                if (challenge.File is not null)
                {
                    var oldPath = Path.Combine(directory, challenge.File.StoredName);
                    if (File.Exists(oldPath)) File.Delete(oldPath);
                }
                replacementFile = new PuzzleFile(fileName, file.Length, storedFileName);
            }
            else if (removeFile && challenge.File is not null)
            {
                var oldPath = Path.Combine(store.GetChallengeDirectory(ctfId, challengeId), challenge.File.StoredName);
                if (File.Exists(oldPath)) File.Delete(oldPath);
                replacementFile = null;
            }

            // A blank flag means no change; changing it clears old solves so players can try again.
            var flagChanged = !string.IsNullOrWhiteSpace(newFlag)
                && !string.Equals(newFlag, challenge.Flag, StringComparison.Ordinal);
            persistedChallenge.Title = name;
            persistedChallenge.Description = description;
            persistedChallenge.Points = points;
            if (flagChanged)
            {
                persistedChallenge.FlagHash = CtfScoreService.HashFlag(newFlag);
                var previousSolves = await db.Solves
                    .Where(solve => solve.ChallengeId == challengeId)
                    .ToListAsync(cancellationToken);
                db.Solves.RemoveRange(previousSolves);
            }
            await db.SaveChangesAsync(cancellationToken);

            challenge.Name = name;
            challenge.Description = description;
            challenge.Points = points;
            challenge.File = replacementFile;
            if (flagChanged)
            {
                challenge.Flag = newFlag;
                challenge.SolvedBy.Clear();
            }

            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            return Results.Ok(ToChallengeResponse(challenge, userId));
        }).RequireAuthorization("CtfManagers");

        // Removing a puzzle also removes its uploaded file from disk.
        app.MapDelete("/api/ctfs/{ctfId:guid}/challenges/{challengeId:guid}", async (
            Guid ctfId,
            Guid challengeId,
            CtfStore store,
            ApplicationDbContext db,
            CancellationToken cancellationToken) =>
        {
            if (!store.TryGetCtf(ctfId, out var ctf) || ctf is null)
            {
                return Results.NotFound(new { message = "CTF not found." });
            }

            var persistedChallenge = await db.Challenges.FindAsync([challengeId], cancellationToken);
            if (persistedChallenge is not null)
            {
                db.Challenges.Remove(persistedChallenge);
                await db.SaveChangesAsync(cancellationToken);
            }

            return store.DeleteChallenge(ctf, challengeId)
                ? Results.NoContent()
                : Results.NotFound(new { message = "Puzzle not found." });
        }).RequireAuthorization("CtfManagers");

        app.MapGet("/api/ctfs/{ctfId:guid}/challenges/{challengeId:guid}/file", (Guid ctfId, Guid challengeId, CtfStore store) =>
        {
            if (!store.TryGetCtf(ctfId, out var ctf)
                || ctf is null
                || !ctf.Challenges.TryGetValue(challengeId, out var challenge)
                || challenge.File is null)
            {
                return Results.NotFound();
            }

            var path = Path.Combine(store.GetChallengeDirectory(ctfId, challengeId), challenge.File.StoredName);
            return File.Exists(path)
                ? Results.File(path, "application/octet-stream", challenge.File.FileName)
                : Results.NotFound();
        }).RequireAuthorization();

        app.MapPost("/api/ctfs/{ctfId:guid}/challenges/{challengeId:guid}/submit", async (
            Guid ctfId,
            Guid challengeId,
            SubmitFlagRequest request,
            ClaimsPrincipal principal,
            CtfStore store,
            CtfScoreService scoreService,
            CancellationToken cancellationToken) =>
        {
            if (!store.TryGetCtf(ctfId, out var ctf)
                || ctf is null
                || !ctf.Challenges.TryGetValue(challengeId, out var challenge))
            {
                return Results.NotFound(new { message = "Puzzle not found." });
            }

            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(userId, out var playerId))
            {
                return Results.Unauthorized();
            }

            var submittedFlag = request.Flag?.Trim() ?? string.Empty;
            var correct = string.Equals(submittedFlag, challenge.Flag, StringComparison.Ordinal);
            if (correct && !challenge.SolvedBy.TryAdd(userId, 0))
            {
                return Results.Ok(new FlagSubmissionResponse(true, "Already solved.", 0));
            }

            var submissionSaved = false;
            try
            {
                var result = await scoreService.RecordSubmissionAsync(
                    challengeId,
                    playerId,
                    submittedFlag,
                    correct,
                    challenge.Points,
                    cancellationToken);
                submissionSaved = true;
                return Results.Ok(new FlagSubmissionResponse(
                    correct,
                    !correct ? "Incorrect flag. Try again."
                        : result.AlreadySolved ? "Already solved."
                        : "Correct flag!",
                    result.PointsAwarded));
            }
            finally
            {
                if (correct && !submissionSaved)
                {
                    challenge.SolvedBy.TryRemove(userId, out _);
                }
            }
        }).RequireAuthorization();
    }

    // Keep the expected flag out of every response sent to the browser.
    private static CtfResponse ToResponse(CtfEvent ctf, string userId) => new(
        ctf.Id,
        ctf.Name,
        ctf.Description,
        ctf.CreatedAt,
        ctf.Challenges.Values
            .OrderByDescending(challenge => challenge.CreatedAt)
            .Select(challenge => ToChallengeResponse(challenge, userId))
            .ToArray());

    private static ChallengeResponse ToChallengeResponse(CtfChallenge challenge, string userId) => new(
        challenge.Id,
        challenge.Name,
        challenge.Description,
        challenge.Points,
        challenge.File?.FileName,
        challenge.File?.Size,
        challenge.SolvedBy.ContainsKey(userId));
}