using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AuthApi.Models.Entities;

[Table("teams")]
public class Team
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public string Name { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation Properties
    public ICollection<TeamMember> TeamMembers { get; set; } = new List<TeamMember>();

    public ICollection<EventParticipant> EventParticipants { get; set; } = new List<EventParticipant>();

    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();

    public ICollection<Solve> Solves { get; set; } = new List<Solve>();

    public ICollection<ScoreSnapshot> ScoreSnapshots { get; set; } = new List<ScoreSnapshot>();
}