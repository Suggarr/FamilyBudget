using FamilyBudget.Core.Enums;

namespace FamilyBudget.Presentation.Telegram.Extensions;

public static class ReceiptErrorExtensions
{
    public static string ToMessage(this ReceiptError receiptError)
    {
        return receiptError switch
        {
            ReceiptError.UserNotFound =>
                "Пользователь не найден.",

            ReceiptError.UserNotInFamily =>
                "Вы не зарегистрированы или не состоите в семье.",

            ReceiptError.ReceiptNotFound =>
                "Чек не найден или недоступен.",

            _ => "Не удалось загрузить чеки. Попробуйте позже."
        };
    }
}
