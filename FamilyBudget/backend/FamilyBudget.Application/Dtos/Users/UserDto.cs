namespace FamilyBudget.Application.Dtos.Users
{
    public record UserDto(Guid Id, Guid? FamilyId, string Name, long? TelegramId, decimal Balance, string? TelegramUsername);
}
