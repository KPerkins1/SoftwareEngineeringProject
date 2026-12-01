using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AuthApi.Models.Entities;

[Table("events")]
public class Event
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public string Name { get; set; } = string.Empty;

    public DateTime StartsAt { get; set; }

    public DateTime EndsAt { get; set; }

    [Required]
    public string Status { get; set; } = string.Empty;

    // Navigation Properties
    public ICollection<Challenge> Challenges { get; set; } = new List<Challenge>();

    public ICollection<EventParticipant> EventParticipants { get; set; } = new List<EventParticipant>();

    public ICollection<ScoreSnapshot> ScoreSnapshots { get; set; } = new List<ScoreSnapshot>();
}