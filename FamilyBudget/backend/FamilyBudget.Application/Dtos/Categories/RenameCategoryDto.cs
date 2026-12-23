namespace FamilyBudget.Application.Dtos.Categories
{
    public record RenameCategoryDto(
        Guid FamilyId,
        Guid CategoryId,
        string NewName);
}
