using AuthApi.Data;
using AuthApi.Models.Entities;
using AuthApi.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AuthApi.Tests;

public sealed class CtfScoreServiceTests
{
    [Fact]
    public async Task RecordSubmissionAsync_PersistsSolveOnceAndUpdatesLeaderboard()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .UseSnakeCaseNamingConvention()
            .Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var player = CreateUser("Player", "player");
        var author = CreateUser("Instructor", "instructor");
        var ctfEvent = new Event { Name = "Test CTF", Status = "active" };
        var challenge = new Challenge
        {
            Event = ctfEvent,
            Author = author,
            Title = "Test challenge",
            Description = "A test challenge",
            Category = "General",
            Difficulty = "Unspecified",
            Points = 75,
            FlagHash = CtfScoreService.HashFlag("correct-flag"),
            IsActive = true
        };
        db.Users.AddRange(player, author);
        db.Events.Add(ctfEvent);
        db.Challenges.Add(challenge);
        await db.SaveChangesAsync();

        var scoreService = new CtfScoreService(db);
        var firstSubmission = await scoreService.RecordSubmissionAsync(
            challenge.Id,
            player.Id,
            "correct-flag",
            isCorrect: true,
            challenge.Points);
        var repeatedSubmission = await scoreService.RecordSubmissionAsync(
            challenge.Id,
            player.Id,
            "correct-flag",
            isCorrect: true,
            challenge.Points);
        var incorrectSubmission = await scoreService.RecordSubmissionAsync(
            challenge.Id,
            player.Id,
            "wrong-flag",
            isCorrect: false,
            challenge.Points);

        Assert.False(firstSubmission.AlreadySolved);
        Assert.Equal(75, firstSubmission.PointsAwarded);
        Assert.True(repeatedSubmission.AlreadySolved);
        Assert.Equal(0, repeatedSubmission.PointsAwarded);
        Assert.False(incorrectSubmission.AlreadySolved);
        Assert.Equal(0, incorrectSubmission.PointsAwarded);
        Assert.Equal(1, await db.Solves.CountAsync());
        Assert.Equal(3, await db.Submissions.CountAsync());
        Assert.DoesNotContain("correct-flag", await db.Submissions
            .Select(submission => submission.SubmittedFlag)
            .ToListAsync());

        await using var verificationDb = new ApplicationDbContext(options);
        Assert.Equal(1, await verificationDb.Solves.CountAsync());
        var storedSolve = await verificationDb.Solves.SingleAsync();
        Assert.Equal(player.Id, storedSolve.UserId);
        var storedSubmission = await verificationDb.Submissions
            .SingleAsync(submission => submission.Id == storedSolve.SubmissionId);
        Assert.Equal(player.Id, storedSubmission.UserId);
        var entries = await new Leaderboard(new DatabaseLeaderboardRepository(verificationDb)).GetEntriesAsync();
        var entry = Assert.Single(entries);
        Assert.Equal(player.Id.ToString(), entry.UserId);
        Assert.Equal(75, entry.Points);
        Assert.Equal(1, entry.ChallengesSolved);
    }

    private static User CreateUser(string username, string role) => new()
    {
        Username = username,
        Email = $"{username.ToLowerInvariant()}@example.com",
        PasswordHash = "test-hash",
        Role = role
    };
}
