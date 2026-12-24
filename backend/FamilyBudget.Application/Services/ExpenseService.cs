using AutoMapper;
using CSharpFunctionalExtensions;
using FamilyBudget.Application.Dtos.Common;
using FamilyBudget.Application.Dtos.Expenses;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Core.Enums;
using FamilyBudget.Core.Interfaces;
using FamilyBudget.Core.Models;

namespace FamilyBudget.Application.Services
{
    public class ExpenseService : IExpenseService
    {
        private readonly IExpenseRepository _expenseRepository;
        private readonly IUserRepository _userRepository;
        private readonly IFinanceWriter _financeWriter;
        private readonly IMapper _mapper;

        public ExpenseService(IExpenseRepository expenseRepository, IUserRepository userRepository, IFinanceWriter financeWriter, IMapper mapper)
        {
            _expenseRepository = expenseRepository;
            _userRepository = userRepository;
            _financeWriter = financeWriter;
            _mapper = mapper;
        }

        public async Task<Result<Guid, ExpenseError>> AddAsync(
            Guid accountId,
            ExpenseRequest expenseRequest,
            Guid? expectedFamilyId = null,
            CancellationToken ct = default)
        {
            var user = await _userRepository.GetByIdAsync(accountId, ct);
            if (user is null)
            {
                return Result.Failure<Guid, ExpenseError>(ExpenseError.UserNotFound);
            }

            if (expectedFamilyId.HasValue &&
                expectedFamilyId.Value != user.FamilyId ||
                user.FamilyId is null)
            {
                return ExpenseError.UserNotInFamily;
            }

            var expenseResult = Expense.Create(
                Guid.NewGuid(),
                user.FamilyId.Value,
                user.Id,
                expenseRequest.Category,
                expenseRequest.Amount,
                expenseRequest.Description,
                expenseRequest.Date.UtcDateTime);

            if (expenseResult.IsFailure)
            {
                return expenseResult.Error;
            }

            var expense = expenseResult.Value;
            
            var debitResult = user.Debit(expense.Amount);

            if (debitResult.IsFailure)
            {
                return ExpenseError.NotEnoughFunds;
            }
            
            var saved = await _financeWriter.TryAddExpenseAsync(expense, ct);

            return saved ? expense.Id : ExpenseError.ExpenseConflict;
            
        }

        public async Task<List<ExpenseDto>> GetByFamilyIdAsync(Guid familyId)
        {
            var expenses = await _expenseRepository.GetByFamilyIdAsync(familyId);
            return _mapper.Map<List<ExpenseDto>>(expenses);
        }

        public async Task<List<ExpenseDto>> GetByPeriodAsync(Guid familyId, DateTime startDate, DateTime endDate)
        {
            var expenses = await _expenseRepository.GetByPeriodAsync(familyId, startDate, endDate);
            return _mapper.Map<List<ExpenseDto>>(expenses);
        }

        public async Task<Result<PagedResult<ExpenseDto>, ExpenseError>> GetPageAsync(Guid accountId,
            int page, int pageSize, CancellationToken cancellationToken = default)
        {
            var user =  await _userRepository.GetByIdAsync(accountId, cancellationToken);
            if (user is null)
            {
                return ExpenseError.UserNotFound;
            }

            if (user.FamilyId is null)
            {
                return ExpenseError.UserNotInFamily;
            }
            var pageExpenses = await _expenseRepository.GetPageByFamilyIdAsync(user.FamilyId.Value, page, pageSize, cancellationToken);
            
            var expensesDto = _mapper.Map<List<ExpenseDto>>(pageExpenses.Items);

            return new PagedResult<ExpenseDto>(
                expensesDto,
                page,
                pageSize,
                pageExpenses.TotalCount);
        }

        public async Task<Result<ExpenseDto, ExpenseError>> GetByIdAsync(Guid accountId, Guid expenseId, CancellationToken ct = default)
        {
            var user =  await _userRepository.GetByIdAsync(accountId, ct);
            if (user is null)
            {
                return ExpenseError.UserNotFound;
            }
            
            if (user.FamilyId is null)
            {
                return ExpenseError.UserNotInFamily;
            }
            
            var expense = await _expenseRepository.GetByIdForFamilyAsync(expenseId, user.FamilyId.Value, ct);
            
            return expense is null 
                ? ExpenseError.ExpenseNotFound 
                : Result.Success<ExpenseDto, ExpenseError>(_mapper.Map<ExpenseDto>(expense));
        }
        
        public async Task<UnitResult<ExpenseError>> DeleteAsync(Guid accountId, Guid expenseId, CancellationToken ct = default)
        {
            var user = await _userRepository.GetByIdAsync(accountId, ct);
            if (user is null)
            {
                return ExpenseError.UserNotFound;
            }

            if (user.FamilyId is null)
            {
                return ExpenseError.UserNotInFamily;
            }
                
            var expense = await _expenseRepository.GetByIdForFamilyAsync(expenseId, user.FamilyId.Value, ct);
            if (expense is null || expense.UserId != user.Id)
            {
                return ExpenseError.ExpenseNotFound;
            }
            
            var deleteResult = await _financeWriter.TryDeleteExpenseAsync(expense, ct);
            if (!deleteResult)
            {
                return ExpenseError.ExpenseConflict;
            }
            
            return UnitResult.Success<ExpenseError>();
        }

        public async Task<UnitResult<ExpenseError>> UpdateAsync(
            Guid accountId,
            Guid expenseId,
            ExpenseRequest expenseRequest,
            CancellationToken ct = default)
        {
            var user = await _userRepository.GetByIdAsync(accountId, ct);
            if (user is null)
            {
                return ExpenseError.UserNotFound;
            }

            if (user.FamilyId is null)
            {
                return ExpenseError.UserNotInFamily;
            }

            var originalExpense = await _expenseRepository.GetByIdForFamilyAsync(expenseId, user.FamilyId.Value, ct);
            if (originalExpense is null || originalExpense.UserId != user.Id)
            {
                return ExpenseError.ExpenseNotFound;
            }
            
            var updatedResult = originalExpense.Update(expenseRequest.Category, expenseRequest.Amount, expenseRequest.Description, expenseRequest.Date.UtcDateTime);
            if (updatedResult.IsFailure)
            {
                return updatedResult.Error;
            }
            var updatedExpense = updatedResult.Value;
            
            var difference = updatedExpense.Amount - originalExpense.Amount;
            if (difference > 0 && user.Balance < difference)
            {
                return ExpenseError.NotEnoughFunds;
            }
            
            var saved = await _financeWriter.TryUpdateExpenseAsync(originalExpense, updatedExpense, ct);
            return saved ?
                UnitResult.Success<ExpenseError>() : 
                UnitResult.Failure(ExpenseError.ExpenseConflict);
        }
    }
}
