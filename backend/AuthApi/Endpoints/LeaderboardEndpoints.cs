using AuthApi.Services;

namespace AuthApi.Endpoints;

public static class LeaderboardEndpoints
{
    public static void MapLeaderboardEndpoints(this WebApplication app)
    {
        app.MapGet("/api/leaderboard", async (
            Leaderboard leaderboard,
            CancellationToken cancellationToken) =>
        {
            var entries = await leaderboard.GetEntriesAsync(cancellationToken);
            return Results.Ok(entries);
        }).RequireAuthorization();
    }
}
