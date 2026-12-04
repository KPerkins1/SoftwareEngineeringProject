using AuthApi.Data;
using AuthApi.Models.Entities;
using AuthApi.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AuthApi.Tests;

public sealed class LeaderboardTests
{
    [Fact]
    public async Task GetScoresAndRank()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .UseSnakeCaseNamingConvention()
            .Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var admin = CreateUser("Admin", "admin");
        var alice = CreateUser("Alice", "player");
        var zoe = CreateUser("Zoe", "player");
        var unsolved = CreateUser("Unsolved", "player");
        var ctfEvent = new Event { Name = "Test CTF", Status = "active" };
        var firstChallenge = CreateChallenge(ctfEvent, admin, "First");
        var secondChallenge = CreateChallenge(ctfEvent, admin, "Second");

        db.Users.AddRange(admin, alice, zoe, unsolved);
        db.Events.Add(ctfEvent);
        db.Challenges.AddRange(firstChallenge, secondChallenge);
        db.Solves.AddRange(
            CreateSolve(alice, firstChallenge, 150),
            CreateSolve(zoe, firstChallenge, 100),
            CreateSolve(zoe, secondChallenge, 50));
        await db.SaveChangesAsync();

        var leaderboard = new Leaderboard(new DatabaseLeaderboardRepository(db));
        var entries = await leaderboard.GetEntriesAsync();

        Assert.Collection(
            entries,
            entry => AssertEntry(entry, 1, alice.Id.ToString(), "Alice", 150, 1),
            entry => AssertEntry(entry, 2, zoe.Id.ToString(), "Zoe", 150, 2),
            entry => AssertEntry(entry, 3, unsolved.Id.ToString(), "Unsolved", 0, 0));
    }

    [Fact]
    public async Task DB_Integration_Query()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .UseSnakeCaseNamingConvention()
            .Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => new DatabaseLeaderboardRepository(db).GetScoresAsync(cancellationSource.Token));
    }

    private static User CreateUser(string username, string role) => new()
    {
        Username = username,
        Email = $"{username.ToLowerInvariant()}@example.com",
        PasswordHash = "test-hash",
        Role = role
    };

    private static Challenge CreateChallenge(Event ctfEvent, User author, string title) => new()
    {
        Event = ctfEvent,
        Author = author,
        Title = title,
        Description = title,
        Category = "Test",
        Difficulty = "Easy",
        Points = 150,
        FlagHash = "test-hash",
        IsActive = true
    };

    private static Solve CreateSolve(User user, Challenge challenge, int points) => new()
    {
        User = user,
        Challenge = challenge,
        PointsAwarded = points,
        Submission = new Submission
        {
            User = user,
            Challenge = challenge,
            SubmittedFlag = "test-flag",
            IsCorrect = true
        }
    };

    private static void AssertEntry(
        LeaderboardEntry entry,
        int rank,
        string userId,
        string displayName,
        int points,
        int challengesSolved)
    {
        Assert.Equal(rank, entry.Rank);
        Assert.Equal(userId, entry.UserId);
        Assert.Equal(displayName, entry.DisplayName);
        Assert.Equal(points, entry.Points);
        Assert.Equal(challengesSolved, entry.ChallengesSolved);
    }
}
