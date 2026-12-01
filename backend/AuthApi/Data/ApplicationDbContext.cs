using AuthApi.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuthApi.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; }
    public DbSet<Team> Teams { get; set; }
    public DbSet<Event> Events { get; set; }
    public DbSet<Tag> Tags { get; set; }
    public DbSet<TeamMember> TeamMembers { get; set; }
    public DbSet<EventParticipant> EventParticipants { get; set; }
    public DbSet<Challenge> Challenges { get; set; }
    public DbSet<ChallengeHint> ChallengeHints { get; set; }
    public DbSet<ChallengeTag> ChallengeTags { get; set; }
    public DbSet<Submission> Submissions { get; set; }
    public DbSet<Solve> Solves { get; set; }
    public DbSet<ScoreSnapshot> ScoreSnapshots { get; set; }
}