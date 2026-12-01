using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AuthApi.Models.Entities;

[Table("submissions")]
public class Submission
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ChallengeId { get; set; }

    public Guid? UserId { get; set; }

    public Guid? TeamId { get; set; }

    [Required]
    public string SubmittedFlag { get; set; } = string.Empty;

    public bool IsCorrect { get; set; }

    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

    // Navigation Properties
    [ForeignKey(nameof(ChallengeId))]
    public Challenge Challenge { get; set; } = null!;

    [ForeignKey(nameof(UserId))]
    public User? User { get; set; }

    [ForeignKey(nameof(TeamId))]
    public Team? Team { get; set; }

    public ICollection<Solve> Solves { get; set; } = new List<Solve>();
}