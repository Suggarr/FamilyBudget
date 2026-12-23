using System.ComponentModel.DataAnnotations;

namespace FamilyBudget.Application.Dtos.Families
{
    public record CreateFamilyDto(
        [Required]
        [MaxLength(Core.Models.Family.MAX_NAME_LENGTH)]
        string Name);
}
