using AutoMapper;
using CSharpFunctionalExtensions;
using FamilyBudget.Application.Dtos.Common;
using FamilyBudget.Application.Dtos.Incomes;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Core.Enums;
using FamilyBudget.Core.Interfaces;
using FamilyBudget.Core.Models;

namespace FamilyBudget.Application.Services
{
    public class IncomeService : IIncomeService
    {
        private readonly IIncomeRepository _incomeRepository;
        private readonly IUserRepository _userRepository;
        private readonly IFinanceWriter _financeWriter;
        private readonly IMapper _mapper;

        public IncomeService(IIncomeRepository incomeRepository, IUserRepository userRepository, IFinanceWriter financeWriter, IMapper mapper)
        {
            _incomeRepository = incomeRepository;
            _userRepository = userRepository;
            _financeWriter = financeWriter;
            _mapper = mapper;
        }

        public async Task<Result<Guid, IncomeError>> AddAsync(Guid accountId, IncomeRequest incomeRequest, CancellationToken ct = default)
        {
            var user = await _userRepository.GetByIdAsync(accountId, ct);
            if (user is null)
            {
                return IncomeError.UserNotFound;
            }

            if (user.FamilyId is null)
            {
                return IncomeError.UserNotInFamily;
            }
            
            var incomeResult = Income.Create(
                Guid.NewGuid(),
                user.FamilyId.Value,
                user.Id,
                incomeRequest.Amount,
                incomeRequest.Source,
                incomeRequest.Date.UtcDateTime);

            if (incomeResult.IsFailure)
            {
                return incomeResult.Error;
            }

            var income = incomeResult.Value;
            
            var result = await _financeWriter.TryAddIncomeAsync(income, ct);
            
            return result ? income.Id : IncomeError.IncomeConflict;
        }

        public async Task<List<IncomeDto>> GetByFamilyAsync(Guid familyId)
        {
            var incomes = await _incomeRepository.GetByFamilyAsync(familyId);
            return _mapper.Map<List<IncomeDto>>(incomes);
        }

        public async Task<List<IncomeDto>> GetByPeriodAsync(
            Guid familyId,
            DateTime from,
            DateTime to)
        {
            var incomes = await _incomeRepository
                .GetByPeriodAsync(familyId, from, to);

            return _mapper.Map<List<IncomeDto>>(incomes);
        }

        public async Task<Result<PagedResult<IncomeDto>, IncomeError>> GetPageAsync(
            Guid accountId,
            int page,
            int pageSize,
            CancellationToken ct = default)
        {
            var user = await  _userRepository.GetByIdAsync(accountId, ct);
            if (user is null)
            {
                return IncomeError.UserNotFound;
            }

            if (user.FamilyId is null)
            {
                return IncomeError.UserNotInFamily;
            }

            var pageIncomes = await _incomeRepository
                .GetPageByFamilyIdAsync(user.FamilyId.Value, page, pageSize, ct);

            var incomesDto = _mapper.Map<List<IncomeDto>>(pageIncomes.Items);
            return new PagedResult<IncomeDto>(
                incomesDto,
                page,
                pageSize,
                pageIncomes.TotalCount);
        }
        public async Task DeleteAsync(Guid id)
        {
            var income = await _incomeRepository.GetByIdAsync(id);
            if (income is null)
                return;

            var user = await _userRepository.GetByIdAsync(income.UserId)
                ?? throw new InvalidOperationException("User not found.");
            var debitResult = user.Debit(income.Amount);
            if (debitResult.IsFailure)
                throw new InvalidOperationException("Income cannot be deleted because the account no longer has enough funds.");

            await _financeWriter.DeleteIncomeAsync(income, user);
        }
    }
}
