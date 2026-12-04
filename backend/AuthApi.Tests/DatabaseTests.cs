using AuthApi.Data;
using AuthApi.Models.Entities;
using AuthApi.Models.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class DatabaseTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ApplicationDbContext _context;

    public DatabaseTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .UseSnakeCaseNamingConvention()
            .Options;

        _context = new ApplicationDbContext(options);

        _context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Fact]
    public void CreateUser_UserIsSaved()
    {
        // Arrange
        var user = new User
        {
            Username = "TestUser",
            Email = "test@example.com",
            PasswordHash = "TestHash",
            Role = "Player"
        };

        // Act
        _context.Users.Add(user); // **BAD LINE**
        _context.SaveChanges();
        _context.ChangeTracker.Clear();

        // Assert
        Assert.Single(_context.Users);
    }

    [Fact]
    public void GetUser_ReturnsCorrectUser()
    {
        // Arrange
        var user = new User
        {
            Username = "TestUser",
            Email = "test@example.com",
            PasswordHash = "TestHash",
            Role = "Player"
        };

        _context.Users.Add(user);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();

        // Act
        var result = _context.Users.Find(user.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("TestUser", result.Username);
    }

    [Fact]
    public void UpdateTag_NameIsUpdated()
    {
        // Arrange
        var tag = new Tag
        {
            Name = "Networking"
        };

        _context.Tags.Add(tag);
        _context.SaveChanges();

        // Act
        tag.Name = "Cybersecurity";
        _context.SaveChanges();
        _context.ChangeTracker.Clear();

        // Assert
        var result = _context.Tags.Find(tag.Id);

        Assert.NotNull(result);
        Assert.Equal("Cybersecurity", result.Name);
    }

    [Fact]
    public void DeleteTag_TagIsRemoved()
    {
        // Arrange
        var tag = new Tag
        {
            Name = "Cryptography"
        };

        _context.Tags.Add(tag);
        _context.SaveChanges();

        // Act
        _context.Tags.Remove(tag);
        _context.SaveChanges();

        // Assert
        Assert.Empty(_context.Tags);
    }

    [Fact]
    public void CreateTeam_TeamIsSaved()
    {
        // Arrange
        var team = new Team
        {
            Name = "Team Alpha"
        };

        // Act
        _context.Teams.Add(team);
        _context.SaveChanges();
        _context.ChangeTracker.Clear();

        // Assert
        var result = _context.Teams.Find(team.Id);

        Assert.NotNull(result);
        Assert.Equal("Team Alpha", result.Name);
    }

    [Fact]
    public void CreateTeamMember_InvalidForeignKey_ThrowsException()
    {
        // Arrange
        var member = new TeamMember
        {
            TeamId = Guid.NewGuid(),
            UserId = Guid.NewGuid()
        };

        // Act
        _context.TeamMembers.Add(member);

        // Assert
        Assert.Throws<DbUpdateException>(() => _context.SaveChanges());
    }
}