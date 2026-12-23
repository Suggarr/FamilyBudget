using CSharpFunctionalExtensions;
using FamilyBudget.Core.Constants;
using FamilyBudget.Core.Enums;

namespace FamilyBudget.Core.Models;

public class Income
{
    public const int MAX_SOURCE_LENGTH = 300;

    private Income(Guid id, Guid familyId, Guid userId, decimal amount, string source, DateTime date)
    {
        Id = id;
        FamilyId = familyId;
        UserId = userId;
        Amount = amount;
        Source = source;
        Date = date;
    }

    public Guid Id { get; }
    public Guid FamilyId { get; }
    public Guid UserId { get; }
    public decimal Amount { get; }
    public string Source { get; }
    public DateTime Date { get; }

    public static Result<Income, IncomeError> Create(
        Guid id,
        Guid familyId,
        Guid userId,
        decimal amount,
        string source,
        DateTime date)
    {
        var validation = Validate(amount, source);
        if (validation.IsFailure)
        {
            return validation.Error;
        }
        if (date > DateTime.UtcNow || date < FinanceConstants.MinAllowableDate)
            return IncomeError.InvalidDate;

        return new Income(
            id, 
            familyId, 
            userId, 
            amount, 
            validation.Value, 
            date);
    }

    public static Result<Income, IncomeError> Restore(
        Guid id,
        Guid familyId,
        Guid userId,
        decimal amount,
        string source,
        DateTime date)
    {
        var validation = Validate(amount, source);
        if (validation.IsFailure)
        {
            return validation.Error;
        }

        return new Income(
            id, 
            familyId, 
            userId, 
            amount, 
            validation.Value, 
            date);
    }
    
    public Result<Income, IncomeError> Update(
        decimal amount,
        string source,
        DateTime date) => Create(Id, FamilyId, UserId, amount, source, date);
    
    private static Result<string, IncomeError> Validate(
        decimal amount,
        string source)
    {
        if (amount <= 0 || amount > FinanceConstants.MAX_AMOUNT || decimal.Round(amount, 2) != amount)
            return IncomeError.InvalidAmount;
        var normalizedSource = source?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedSource) || normalizedSource.Length > MAX_SOURCE_LENGTH)
            return IncomeError.InvalidSource;

        return normalizedSource;
    }
}