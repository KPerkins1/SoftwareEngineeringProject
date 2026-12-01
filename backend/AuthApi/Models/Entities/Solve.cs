using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AuthApi.Models.Entities;

[Table("solves")]
public class Solve
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid SubmissionId { get; set; }

    public Guid ChallengeId { get; set; }

    public Guid? UserId { get; set; }

    public Guid? TeamId { get; set; }

    public DateTime SolvedAt { get; set; } = DateTime.UtcNow;

    public int PointsAwarded { get; set; }

    // Navigation Properties
    [ForeignKey(nameof(SubmissionId))]
    public Submission Submission { get; set; } = null!;

    [ForeignKey(nameof(ChallengeId))]
    public Challenge Challenge { get; set; } = null!;

    [ForeignKey(nameof(UserId))]
    public User? User { get; set; }

    [ForeignKey(nameof(TeamId))]
    public Team? Team { get; set; }
}