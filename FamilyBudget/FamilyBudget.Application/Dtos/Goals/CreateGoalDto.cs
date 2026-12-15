namespace FamilyBudget.Application.Dtos.Goals
{
    public record CreateGoalDto(
        Guid FamilyId,
        string Title,
        decimal TargetAmount);
}
