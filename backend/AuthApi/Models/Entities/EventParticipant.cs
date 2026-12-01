using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AuthApi.Models.Entities;

[Table("event_participants")]
public class EventParticipant
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid EventId { get; set; }

    public Guid? UserId { get; set; }

    public Guid? TeamId { get; set; }

    public DateTime JoinedAt  { get; set; } = DateTime.UtcNow;

    // Navigation Properties
    [ForeignKey(nameof(EventId))]
    public Event Event { get; set; } = null!;

    [ForeignKey(nameof(UserId))]
    public User? User { get; set; }

    [ForeignKey(nameof(TeamId))]
    public Team? Team { get; set; }
}