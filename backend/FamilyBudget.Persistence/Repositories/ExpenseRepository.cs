using AutoMapper;
using FamilyBudget.Core.Enums;
using FamilyBudget.Core.Interfaces;
using FamilyBudget.Core.Models;
using FamilyBudget.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace FamilyBudget.Persistence.Repositories
{
    public class ExpenseRepository : IExpenseRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;

        public ExpenseRepository(ApplicationDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<List<Expense>> GetByFamilyIdAsync(Guid familyId)
        {
            var expenseEntities = await _context.Expenses
                .AsNoTracking()
                .Where(e => e.FamilyId == familyId)
                .ToListAsync();

            return _mapper.Map<List<Expense>>(expenseEntities);
        }

        public async Task<List<Expense>> GetByUserIdAsync(Guid userId)
        {
            var expenseEntities = await _context.Expenses
                .AsNoTracking()
                .Where(e => e.UserId == userId)
                .ToListAsync();

            return _mapper.Map<List<Expense>>(expenseEntities);
        }

        public async Task<Expense?> GetByIdAsync(Guid id)
        {
            var entity = await _context.Expenses.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
            return entity is null ? null : _mapper.Map<Expense>(entity);
        }

        public async Task<List<Expense>> GetByPeriodAsync(Guid familyId, DateTime startDate, DateTime endDate)
        {
            var expenseEntities = await _context.Expenses
                .AsNoTracking()
                .Where(e => e.FamilyId == familyId
                    && e.Date >= startDate
                    && e.Date < endDate)
                .ToListAsync();

            return _mapper.Map<List<Expense>>(expenseEntities);
        }

        public async Task<(List<Expense> Items, int TotalCount)> GetPageByFamilyIdAsync(Guid familyId, int page, int pageSize,
            CancellationToken ct = default)
        {
            var queryExpenses = _context.Expenses
                .AsNoTracking()
                .Where(e => e.FamilyId == familyId);

            int totalCount = await queryExpenses.CountAsync(ct);
            
            var expenses = await queryExpenses
                .OrderByDescending(e => e.Date)
                .ThenBy(e => e.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);
            
            return (_mapper.Map<List<Expense>>(expenses), totalCount);
        }

        public async Task<Expense?> GetByIdForFamilyAsync(Guid expenseId, Guid familyId, CancellationToken ct = default)
        {
            var expense = await _context.Expenses
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.FamilyId == familyId && e.Id == expenseId, ct);
            
            return expense is null ? null : _mapper.Map<Expense>(expense);
        }
        public async Task<Guid> AddAsync(Expense expense)
        {
            var expenseEntity = _mapper.Map<ExpenseEntity>(expense);

            await _context.Expenses.AddAsync(expenseEntity);
            await _context.SaveChangesAsync();

            return expense.Id;
        }

        public async Task<Guid> DeleteAsync(Guid id)
        {
            var entity = await _context.Expenses.FindAsync(id);
            if (entity != null)
            {
                _context.Expenses.Remove(entity);
                await _context.SaveChangesAsync();
            }

            return id;
        }

        public async Task<Guid> UpdateAsync(Guid id, decimal amount, string description, DateTime date, ExpenseCategory category)
        {
            await _context.Expenses
                .Where(e => e.Id == id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(e => e.Amount, amount)
                    .SetProperty(e => e.Description, description)
                    .SetProperty(e => e.Date, date)
                    .SetProperty(e => e.Category, category));

            return id;
        }
    }
}
