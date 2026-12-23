using FamilyBudget.Core.Enums;

namespace FamilyBudget.Presentation.Telegram.Extensions;

public static class IncomeErrorExtensions
{
    public static string ToMessage(this IncomeError incomeError)
    {
        return incomeError switch
        {
            IncomeError.UserNotFound =>
                "Пользователь не найден.",

            IncomeError.UserNotInFamily =>
                "Пользователь не состоит в семье.",

            IncomeError.InvalidAmount =>
                "Некорректная сумма дохода.",

            IncomeError.InvalidSource =>
                "Некорректный источник дохода.",

            IncomeError.InvalidDate =>
                "Некорректная дата дохода.",

            IncomeError.IncomeConflict =>
                "Не удалось сохранить доход. Повторите попытку.",
            
            _ => "Не удалось добавить доход. Попробуйте позже."
        };
    }
}