using System.Security.Cryptography;
using System.Text;
using AuthApi.Data;
using AuthApi.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuthApi.Services;

public sealed record CtfScoreSubmissionResult(bool AlreadySolved, int PointsAwarded);

public sealed class CtfScoreService(ApplicationDbContext db)
{
    public async Task<CtfScoreSubmissionResult> RecordSubmissionAsync(
        Guid challengeId,
        Guid userId,
        string submittedFlag,
        bool isCorrect,
        int points,
        CancellationToken cancellationToken = default)
    {
        var alreadySolved = isCorrect && await db.Solves.AnyAsync(
            solve => solve.ChallengeId == challengeId && solve.UserId == userId,
            cancellationToken);
        var submission = new Submission
        {
            ChallengeId = challengeId,
            UserId = userId,
            SubmittedFlag = HashFlag(submittedFlag),
            IsCorrect = isCorrect
        };
        db.Submissions.Add(submission);

        if (isCorrect && !alreadySolved)
        {
            db.Solves.Add(new Solve
            {
                Submission = submission,
                ChallengeId = challengeId,
                UserId = userId,
                PointsAwarded = points
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        return new CtfScoreSubmissionResult(
            alreadySolved,
            isCorrect && !alreadySolved ? points : 0);
    }

    public static string HashFlag(string flag) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(flag)));
}
