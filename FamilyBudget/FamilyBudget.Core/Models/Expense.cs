using CSharpFunctionalExtensions;
using FamilyBudget.Core.Constants;
using FamilyBudget.Core.Enums;

namespace FamilyBudget.Core.Models;

public class Expense
{
    public const int MAX_DESCRIPTION_LENGTH = 300;
    public const decimal MAX_AMOUNT = 9999999999999999.99m;
    
    private Expense(Guid id, Guid familyId, Guid userId, ExpenseCategory category, decimal amount,
        string description, DateTime date)
    {
        Id = id;
        FamilyId = familyId;
        UserId = userId;
        Category = category;
        Amount = amount;
        Description = description;
        Date = date;
    }

    public Guid Id { get; }
    public Guid FamilyId { get; }
    public Guid UserId { get; }
    public ExpenseCategory Category { get; }
    public decimal Amount{ get; }
    public string Description { get; }
    public DateTime Date { get; }

    public static Result<Expense, CreateExpenseError> Create(Guid id, Guid familyId, Guid userId, ExpenseCategory category, decimal amount,
        string description, DateTime date)
    {
        var validation = Validate(category, amount, description);
        if (validation.IsFailure)
        {
            return validation.Error;
        }

        if (date > DateTime.UtcNow || date < FinanceConstants.MinAllowableDate)
        {
            return CreateExpenseError.InvalidDate;
        }

        return new Expense(
            id,
            familyId,
            userId,
            category,
            amount,
            validation.Value,
            date);
    }

    public static Result<Expense, CreateExpenseError> Restore(Guid id, Guid familyId, Guid userId,
        ExpenseCategory category, decimal amount,
        string description, DateTime date)
    {
        var validation = Validate(category, amount, description);
        if (validation.IsFailure)
        {
            return validation.Error;
        }
        
        return new Expense(
            id, 
            familyId, 
            userId,
            category, 
            amount, 
            validation.Value,
            date);
    }
    private static Result<string, CreateExpenseError> Validate(ExpenseCategory category, decimal amount,
        string description)
    {
        if (!Enum.IsDefined(typeof(ExpenseCategory), category))
        {
            return CreateExpenseError.InvalidCategory;
        }
        if (amount <= 0 || amount > MAX_AMOUNT || decimal.Round(amount, 2) != amount)
        { 
            return CreateExpenseError.InvalidAmount;
        }

        var normalizedDescription = description?.Trim(); 
        if (string.IsNullOrWhiteSpace(normalizedDescription) || normalizedDescription.Length > MAX_DESCRIPTION_LENGTH)
        {
            return CreateExpenseError.InvalidDescription;
        }
        
        return normalizedDescription;
    }
}
