namespace FamilyBudget.Application.Dtos.Goals
{
    public record GoalDto(
        Guid Id,
        Guid FamilyId,
        string Title,
        decimal TargetAmount,
        decimal CurrentAmount,
        decimal ProgressPercent,
        bool IsCompleted);
}
