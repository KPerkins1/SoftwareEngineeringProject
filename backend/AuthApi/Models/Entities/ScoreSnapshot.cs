using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AuthApi.Models.Entities;

[Table("score_snapshots")]
public class ScoreSnapshot
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid EventId { get; set; }

    public Guid? UserId { get; set; }

    public Guid? TeamId { get; set; }

    public int Score { get; set; }

    public int Rank { get; set; }

    public DateTime CapturedAt { get; set; } = DateTime.UtcNow;

    // Navigation Properties
    [ForeignKey(nameof(EventId))]
    public Event Event { get; set; } = null!;

    [ForeignKey(nameof(UserId))]
    public User? User { get; set; }

    [ForeignKey(nameof(TeamId))]
    public Team? Team { get; set; }
}