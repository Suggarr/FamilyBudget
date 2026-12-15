using FamilyBudget.Application.Dtos.Histories;

namespace FamilyBudget.Application.Interfaces;

public interface IFamilyHistoryService
{
    public Task<FamilyHistoryPageDto> GetFamilyHistoryAsync(Guid familyId, int page, int pageSize = 10);
}