namespace FamilyBudget.Application.Dtos.Users
{
    public record CreateUserDto(Guid FamilyId, string Name, long TelegramId);
}
