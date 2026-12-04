using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace AuthApi.Models.Entities;

[Table("users")]
[Index(nameof(Email), IsUnique = true)]
public class User
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation Properties
    public ICollection<TeamMember> TeamMembers { get; set; } = new List<TeamMember>();

    public ICollection<EventParticipant> EventParticipants { get; set; } = new List<EventParticipant>();

    public ICollection<Challenge> Challenges { get; set; } = new List<Challenge>();

    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();

    public ICollection<Solve> Solves { get; set; } = new List<Solve>();

    public ICollection<ScoreSnapshot> ScoreSnapshots { get; set; } = new List<ScoreSnapshot>();
}