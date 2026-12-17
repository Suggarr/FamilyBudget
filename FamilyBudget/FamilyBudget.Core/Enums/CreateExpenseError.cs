namespace FamilyBudget.Core.Enums;

public enum CreateExpenseError
{
    UserNotFound,
    UserNotInFamily,
    InvalidCategory,
    InvalidAmount,
    InvalidDescription,
    InvalidDate,
    NotEnoughFunds,
    ExpenseConflict
}