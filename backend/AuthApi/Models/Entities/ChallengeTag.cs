using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AuthApi.Models.Entities;

[Table("challenge_tags")]
[PrimaryKey(nameof(ChallengeId), nameof(TagId))]
public class ChallengeTag
{
    public Guid ChallengeId { get; set; }

    public Guid TagId { get; set; }

    // Navigation Properties
    [ForeignKey(nameof(ChallengeId))]
    public Challenge Challenge { get; set; } = null!;

    [ForeignKey(nameof(TagId))]
    public Tag Tag { get; set; } = null!;
}