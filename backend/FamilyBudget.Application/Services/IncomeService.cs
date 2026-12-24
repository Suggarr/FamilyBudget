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

        public async Task<Result<IncomeDto, IncomeError>> GetByIdAsync(Guid accountId, Guid incomeId, CancellationToken ct = default)
        {
            var user =  await _userRepository.GetByIdAsync(accountId, ct);
            if (user is null)
            {
                return IncomeError.UserNotFound;
            }

            if (user.FamilyId is null)
            {
                return IncomeError.UserNotInFamily;
            }

            var income = await _incomeRepository.GetByIdForFamilyAsync(incomeId, user.FamilyId.Value, ct);

            return income is null
                ? IncomeError.IncomeNotFound
                : Result.Success<IncomeDto, IncomeError>(_mapper.Map<IncomeDto>(income));
        }

        public async Task<UnitResult<IncomeError>> DeleteAsync(Guid accountId, Guid incomeId, CancellationToken ct = default)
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

            var income = await _incomeRepository.GetByIdForFamilyAsync(incomeId, user.FamilyId.Value, ct);
            if (income is null || income.UserId != user.Id)
            {
                return IncomeError.IncomeNotFound;
            }

            var debitResult = user.Debit(income.Amount);
            if (debitResult.IsFailure)
            {
                return IncomeError.NotEnoughFunds;
            }

            var deleteResult = await _financeWriter.TryDeleteIncomeAsync(income, ct);

            return deleteResult
                ? UnitResult.Success<IncomeError>()
                : IncomeError.IncomeConflict;
        }

        public async Task<UnitResult<IncomeError>> UpdateAsync(Guid accountId, Guid incomeId, IncomeRequest incomeRequest,
            CancellationToken ct = default)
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

            var originalIncome = await _incomeRepository.GetByIdForFamilyAsync(incomeId, user.FamilyId.Value, ct);
            if (originalIncome is null || originalIncome.UserId != user.Id)
            {
                return IncomeError.IncomeNotFound;
            }

            var updatedResult = originalIncome.Update(incomeRequest.Amount, incomeRequest.Source, incomeRequest.Date.UtcDateTime);
            if (updatedResult.IsFailure)
            {
                return updatedResult.Error;
            }
            var updatedIncome = updatedResult.Value;

            var difference = updatedIncome.Amount - originalIncome.Amount;
            if (difference < 0 && user.Balance < -difference)
            {
                return IncomeError.NotEnoughFunds;
            }

            var saved = await _financeWriter.TryUpdateIncomeAsync(originalIncome, updatedIncome, ct);
            return saved ?
                UnitResult.Success<IncomeError>() :
                UnitResult.Failure(IncomeError.IncomeConflict);
        }
    }
}
