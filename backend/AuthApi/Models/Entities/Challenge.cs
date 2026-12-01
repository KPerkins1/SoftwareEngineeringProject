using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AuthApi.Models.Entities;

[Table("challenges")]
public class Challenge
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid EventId { get; set; }

    public Guid AuthorId { get; set; }

    [Required]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    [Required]
    public string Category { get; set; } = string.Empty;

    [Required]
    public string Difficulty { get; set; } = string.Empty;

    public int Points { get; set; }

    [Required]
    public string FlagHash { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation Properties
    [ForeignKey(nameof(EventId))]
    public Event Event { get; set; } = null!;

    [ForeignKey(nameof(AuthorId))]
    public User Author { get; set; } = null!;

    public ICollection<ChallengeHint> ChallengeHints { get; set; } = new List<ChallengeHint>();

    public ICollection<ChallengeTag> ChallengeTags { get; set; } = new List<ChallengeTag>();

    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();

    public ICollection<Solve> Solves { get; set; } = new List<Solve>();
}