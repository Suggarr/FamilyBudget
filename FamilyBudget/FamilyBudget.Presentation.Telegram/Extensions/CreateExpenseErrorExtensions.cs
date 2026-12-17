using FamilyBudget.Core.Enums;

namespace FamilyBudget.Presentation.Telegram.Extensions;

public static class CreateExpenseErrorExtensions
{
    public static string ToMessage(this CreateExpenseError createExpenseError)
    {
        return createExpenseError switch
        {
            CreateExpenseError.UserNotFound =>
                "Пользователь не найден.",

            CreateExpenseError.UserNotInFamily =>
                "Пользователь не состоит в семье.",

            CreateExpenseError.InvalidCategory =>
                "Некорректная категория расхода.",

            CreateExpenseError.InvalidAmount =>
                "Некорректная сумма расхода.",

            CreateExpenseError.InvalidDescription =>
                "Некорректное описание расхода.",

            CreateExpenseError.NotEnoughFunds =>
                "Недостаточно средств на счете.",

            CreateExpenseError.InvalidDate =>
                "Некорректная дата",
            
            CreateExpenseError.ExpenseConflict =>
                "Не удалось сохранить расход. Повторите попытку.",

            _ => "Не удалось добавить расход."
        };
    }
}