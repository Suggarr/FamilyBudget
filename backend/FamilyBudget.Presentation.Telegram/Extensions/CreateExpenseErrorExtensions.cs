using FamilyBudget.Core.Enums;

namespace FamilyBudget.Presentation.Telegram.Extensions;

public static class CreateExpenseErrorExtensions
{
    public static string ToMessage(this ExpenseError expenseError)
    {
        return expenseError switch
        {
            ExpenseError.UserNotFound =>
                "Пользователь не найден.",

            ExpenseError.UserNotInFamily =>
                "Пользователь не состоит в семье.",

            ExpenseError.InvalidCategory =>
                "Некорректная категория расхода.",

            ExpenseError.InvalidAmount =>
                "Некорректная сумма расхода.",

            ExpenseError.InvalidDescription =>
                "Некорректное описание расхода.",

            ExpenseError.NotEnoughFunds =>
                "Недостаточно средств на счете.",

            ExpenseError.InvalidDate =>
                "Некорректная дата",
            
            ExpenseError.ExpenseConflict =>
                "Не удалось сохранить расход. Повторите попытку.",

            _ => "Не удалось добавить расход. Попробуйте позже."
        };
    }
}