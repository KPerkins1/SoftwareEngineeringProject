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

public sealed class DemoLeaderboardRepository : ILeaderboardRepository
{
    internal static readonly IReadOnlyList<LeaderboardScore> DemoScores =
    [
        new("demo-1", "Evan", 2450, 12),
        new("demo-2", "Kaitlynn", 2100, 10),
        new("demo-3", "Gertrude", 1850, 9),
        new("demo-4", "Thomas", 1425, 7),
        new("demo-5", "Nathan", 900, 5)
    ];

    public Task<IReadOnlyList<LeaderboardScore>> GetScoresAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(DemoScores);
    }
}

public sealed class Leaderboard(ILeaderboardRepository repository)
{
    public Leaderboard() : this(new DemoLeaderboardRepository())
    {
    }

    public async Task<IReadOnlyList<LeaderboardEntry>> GetEntriesAsync(
        CancellationToken cancellationToken = default)
    {
        var scores = await repository.GetScoresAsync(cancellationToken);
        return Rank(scores);
    }

    public IReadOnlyList<LeaderboardEntry> GetEntries(
        IEnumerable<LeaderboardScore>? scores = null)
    {
        return Rank(scores ?? DemoLeaderboardRepository.DemoScores);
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