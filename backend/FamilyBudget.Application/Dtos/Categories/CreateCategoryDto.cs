namespace FamilyBudget.Application.Dtos.Categories
{
    public record CreateCategoryDto(
        Guid FamilyId,
        string Name);
}
