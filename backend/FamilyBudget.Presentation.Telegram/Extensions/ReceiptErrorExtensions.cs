using FamilyBudget.Application.Validation;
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

            ReceiptError.InvalidCategory =>
                "Некорректная категория чека.",

            ReceiptError.InvalidExpense =>
                "Некорректный расход.",

            ReceiptError.NotEnoughFunds =>
                "Недостаточно средств на счете.",

            ReceiptError.ReceiptConflict =>
                "Не удалось подтвердить чек. Возможно, он уже обработан. Обновите историю чеков.",

            ReceiptError.EmptyImage =>
                "Файл чека пуст. Отправьте другое изображение.",

            ReceiptError.ImageTooLarge =>
                $"Файл слишком большой. Максимальный размер изображения чека — {ReceiptImageValidator.MaxReceiptImageBytes / (1024 * 1024)} МБ.",

            ReceiptError.UnsupportedImageFormat =>
                "Этот файл не является поддерживаемым изображением. Отправьте чек в формате JPG, PNG или WebP.",

            ReceiptError.ImageUnavailable =>
                "Не удалось загрузить чек из Telegram. Отправьте его ещё раз.",

            ReceiptError.RecognitionTimeout =>
                "Распознавание заняло слишком много времени. Попробуйте отправить чек ещё раз.",

            ReceiptError.RecognitionUnavailable =>
                "Сервис распознавания недоступен. Попробуйте позже.",

            ReceiptError.RecognitionFailed =>
                "Не удалось распознать чек. Попробуйте отправить более чёткое изображение или файл без сжатия.",

            ReceiptError.ProcessingFailed =>
                "Не удалось обработать чек. Попробуйте отправить изображение ещё раз.",

            _ => "Не удалось загрузить чеки. Попробуйте позже."
        };
    }
}
