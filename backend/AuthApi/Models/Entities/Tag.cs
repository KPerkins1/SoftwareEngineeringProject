using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AuthApi.Models.Entities;

[Table("tags")]
public class Tag
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public string Name { get; set; } = string.Empty;

    // Navigation Properties
    public ICollection<ChallengeTag> ChallengeTags { get; set; } = new List<ChallengeTag>();
}