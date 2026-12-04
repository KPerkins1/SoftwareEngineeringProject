using AuthApi.Data;
using Microsoft.EntityFrameworkCore;

namespace AuthApi.Services;

public sealed record LeaderboardScore(
    string UserId,
    string DisplayName,
    int Points,
    int ChallengesSolved);

public sealed record LeaderboardEntry(
    int Rank,
    string UserId,
    string DisplayName,
    int Points,
    int ChallengesSolved);

public interface ILeaderboardRepository
{
    Task<IReadOnlyList<LeaderboardScore>> GetScoresAsync(
        CancellationToken cancellationToken = default);
}

public sealed class DatabaseLeaderboardRepository(ApplicationDbContext db) : ILeaderboardRepository
{
    public async Task<IReadOnlyList<LeaderboardScore>> GetScoresAsync(
        CancellationToken cancellationToken = default)
    {
        return await db.Users
            .AsNoTracking()
            .Where(user => user.Role == "player")
            .Select(user => new LeaderboardScore(
                user.Id.ToString().ToLower(),
                user.Username,
                user.Solves.Sum(solve => (int?)solve.PointsAwarded) ?? 0,
                user.Solves.Select(solve => solve.ChallengeId).Distinct().Count()))
            .ToListAsync(cancellationToken);
    }
}

public sealed class Leaderboard(ILeaderboardRepository repository)
{
    public async Task<IReadOnlyList<LeaderboardEntry>> GetEntriesAsync(
        CancellationToken cancellationToken = default)
    {
        var scores = await repository.GetScoresAsync(cancellationToken);
        return Rank(scores);
    }

    private static IReadOnlyList<LeaderboardEntry> Rank(
        IEnumerable<LeaderboardScore> scores)
    {
        return scores
            .OrderByDescending(score => score.Points)
            .ThenBy(score => score.DisplayName, StringComparer.OrdinalIgnoreCase)
            .Select((score, index) => new LeaderboardEntry(
                index + 1,
                score.UserId,
                score.DisplayName,
                score.Points,
                score.ChallengesSolved))
            .ToArray();
    }
}