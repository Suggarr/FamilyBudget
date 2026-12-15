using System.ComponentModel.DataAnnotations;

namespace FamilyBudget.Application.Dtos.Families;

public record FamilyInviteDto([Required] string Code);