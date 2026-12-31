using System.Globalization;
using CSharpFunctionalExtensions;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Application.Validation;
using FamilyBudget.Core.Enums;
using FamilyBudget.Presentation.Telegram.Extensions;
using FamilyBudget.Presentation.Telegram.Keyboards;
using FamilyBudget.Presentation.Telegram.Receipts;
using FamilyBudget.Presentation.Telegram.State;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;

namespace FamilyBudget.Presentation.Telegram.Handlers;

public class ReceiptHandler
{
    private readonly IReceiptService _receiptService;
    private readonly IUserService _userService;
    private readonly UserStateService _state;
    private readonly IReceiptJobService _jobs;
    private readonly ILogger<ReceiptHandler> _logger;

    public ReceiptHandler(
        IReceiptService receiptService,
        IUserService userService,
        UserStateService state,
        IReceiptJobService jobs,
        ILogger<ReceiptHandler> logger)
    {
        _receiptService = receiptService;
        _userService = userService;
        _state = state;
        _jobs = jobs;
        _logger = logger;
    }

    public async Task StartAsync(ITelegramBotClient bot, CallbackQuery query)
    {
        _state.Set(query.From.Id, UserState.WaitingForReceiptPhoto);
        await bot.SendMessage(
            query.Message!.Chat.Id,
            "📷 Отправьте фотографию чека или прикрепите изображение как файл без сжатия (JPG, PNG или WebP). " +
            "После распознавания выберите категорию, чтобы подтвердить расход.");
    }

    public async Task HandlePhotoAsync(
        ITelegramBotClient bot,
        Message message,
        CancellationToken cancellationToken)
    {
        var photo = message.Photo![^1];
        await HandleImageAsync(bot, message, photo, cancellationToken);
    }

    public async Task HandleDocumentAsync(
        ITelegramBotClient bot,
        Message message,
        CancellationToken cancellationToken)
    {
        var document = message.Document!;
        await HandleImageAsync(bot, message, document, cancellationToken);
    }

    private async Task HandleImageAsync(
        ITelegramBotClient bot,
        Message message,
        FileBase file,
        CancellationToken cancellationToken)
    {
        var telegramUserId = message.From?.Id;
        if (telegramUserId is null)
            return;

        if (_state.Get(telegramUserId.Value) != UserState.WaitingForReceiptPhoto)
        {
            await bot.SendMessage(
                message.Chat.Id,
                "Для добавления чека выберите «➕ Расход» → «📷 По фото чека».",
                cancellationToken: cancellationToken);
            return;
        }

        var user = await _userService.GetByTelegramIdAsync(telegramUserId.Value);
        if (user?.FamilyId is null)
        {
            _state.Clear(telegramUserId.Value);
            await bot.SendMessage(
                message.Chat.Id,
                "Сначала зарегистрируйтесь и присоединитесь к семье.",
                cancellationToken: cancellationToken);
            return;
        }

        if (ReceiptImageValidator.ValidateSize(file.FileSize) is { } error)
        {
            await bot.SendMessage(
                message.Chat.Id,
                error.ToMessage(),
                cancellationToken: cancellationToken);
            return;
        }

        if (!await _jobs.EnqueueTelegramAsync(user.Id, user.FamilyId.Value, message.Chat.Id,
                file.FileId, file.FileSize, cancellationToken))
        {
            await bot.SendMessage(
                message.Chat.Id,
                "Очередь распознавания заполнена. Попробуйте отправить чек немного позже.",
                cancellationToken: cancellationToken);
            return;
        }

        _state.Clear(telegramUserId.Value);
        await bot.SendMessage(
            message.Chat.Id,
            "✅ Чек в очереди на распознавание. Пока можно пользоваться другими командами бота.",
            cancellationToken: cancellationToken);
    }

    public async Task ConfirmAsync(ITelegramBotClient bot, CallbackQuery query, CancellationToken ct = default)
    {
        var parts = query.Data!.Split(':');
        if (parts.Length != 3 || !Guid.TryParse(parts[1], out var receiptId) ||
            !int.TryParse(parts[2], out var categoryValue) ||
            !Enum.IsDefined(typeof(ExpenseCategory), categoryValue))
        {
            await bot.SendMessage(query.Message!.Chat.Id, "Некорректные данные чека.", cancellationToken: ct);
            return;
        }

        var providerSubject = query.From.Id.ToString(CultureInfo.InvariantCulture);
        Result<Guid, ReceiptError> result;

        try
        {
            result = await _receiptService.ConfirmByExternalLoginAsync(
                ExternalLoginProvider.Telegram,
                providerSubject,
                receiptId,
                (ExpenseCategory)categoryValue,
                ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Receipt {ReceiptId} confirmation failed", receiptId);
            await bot.SendMessage(
                query.Message!.Chat.Id,
                "Не удалось подтвердить чек.",
                cancellationToken: ct);
            return;
        }

        if (result.IsFailure)
        {
            await bot.SendMessage(
                query.Message!.Chat.Id,
                result.Error.ToMessage(),
                cancellationToken: ct);
            return;
        }
        await bot.SendMessage(
            query.Message!.Chat.Id,
            "✅ Чек подтверждён, расход добавлен.",
            replyMarkup: KeyboardFactory.MainMenu(),
            cancellationToken: ct);
    }

    public async Task RejectAsync(ITelegramBotClient bot, CallbackQuery query)
    {
        var receiptIdText = query.Data!["receipt_reject:".Length..];
        if (!Guid.TryParse(receiptIdText, out var receiptId))
        {
            await bot.SendMessage(query.Message!.Chat.Id, "Некорректные данные чека.");
            return;
        }

        try
        {
            await _receiptService.RejectAsync(receiptId);
            await bot.SendMessage(
                query.Message!.Chat.Id,
                "Чек не будет учтён в расходах.",
                replyMarkup: KeyboardFactory.MainMenu());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Receipt {ReceiptId} rejection failed", receiptId);
            await bot.SendMessage(query.Message!.Chat.Id, "Не удалось отклонить чек.");
        }
    }
}
