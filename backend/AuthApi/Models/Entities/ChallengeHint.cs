using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AuthApi.Models.Entities;

[Table("challenge_hints")]
public class ChallengeHint
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ChallengeId { get; set; }

    [Required]
    public string Content { get; set; } = string.Empty;

    public int Cost { get; set; }

    public int SortOrder { get; set; }

    // Navigation Properies
    [ForeignKey(nameof(ChallengeId))]
    public Challenge Challenge { get; set; } = null!;
}