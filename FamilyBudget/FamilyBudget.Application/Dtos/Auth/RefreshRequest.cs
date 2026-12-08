using System.ComponentModel.DataAnnotations;

namespace FamilyBudget.Application.Dtos.Auth;

public record RefreshRequest(
    [Required] string RefreshToken
    );