using System.ComponentModel.DataAnnotations;

namespace FamilyBudget.Core.Dtos.Family;

public record FamilyInviteDto([Required] string Code);