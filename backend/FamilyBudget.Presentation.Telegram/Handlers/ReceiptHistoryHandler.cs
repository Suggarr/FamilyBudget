using System.Globalization;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Core.Enums;
using FamilyBudget.Presentation.Telegram.Extensions;
using FamilyBudget.Presentation.Telegram.Keyboards;
using FamilyBudget.Presentation.Telegram.Receipts;
using Telegram.Bot;
using Telegram.Bot.Types;

namespace FamilyBudget.Presentation.Telegram.Handlers;

public sealed class ReceiptHistoryHandler
{
    private const int ReceiptPageSize = 5;
    private const int ItemPageSize = 8;

    private readonly IReceiptService _receiptService;

    public ReceiptHistoryHandler(IReceiptService receiptService)
    {
        _receiptService = receiptService;
    }

    public async Task ShowListAsync(
        ITelegramBotClient bot,
        CallbackQuery query,
        int page = 1,
        CancellationToken ct = default)
    {
        if (query.Message is null)
            return;

        var providerSubject = query.From.Id.ToString(CultureInfo.InvariantCulture);

        var history = await _receiptService.GetPageByExternalLoginAsync(
            ExternalLoginProvider.Telegram,
            providerSubject,
            page,
            ReceiptPageSize,
            ct);

        if (history.IsSuccess &&
            history.Value.TotalPages > 0 &&
            page > history.Value.TotalPages)
        {
            history = await _receiptService.GetPageByExternalLoginAsync(
                ExternalLoginProvider.Telegram,
                providerSubject,
                history.Value.TotalPages,
                ReceiptPageSize,
                ct);
        }
        if (history.IsFailure)
        {
            await bot.SendMessage(
                query.Message.Chat.Id,
                history.Error.ToMessage(),
                cancellationToken: ct);
            return;
        }

        var historyResult = history.Value;

        await bot.EditMessageText(
            query.Message.Chat.Id,
            query.Message.MessageId,
            ReceiptHistoryMessageFormatter.FormatList(historyResult),
            replyMarkup: ReceiptHistoryKeyboard.CreateList(historyResult),
            cancellationToken: ct);
    }

    public async Task ShowDetailsAsync(
        ITelegramBotClient bot,
        CallbackQuery query,
        Guid receiptId,
        int itemPage,
        ReceiptNavigationOrigin origin,
        int originPage,
        CancellationToken ct = default)
    {
        if (query.Message is null)
            return;

        var result = await _receiptService.GetByIdByExternalLoginAsync(
            ExternalLoginProvider.Telegram,
            query.From.Id.ToString(CultureInfo.InvariantCulture),
            receiptId,
            ct);

        if (result.IsFailure)
        {
            if (result.Error != ReceiptError.ReceiptNotFound)
            {
                await bot.SendMessage(
                    query.Message.Chat.Id,
                    result.Error.ToMessage(),
                    cancellationToken: ct);
                return;
            }

            await bot.EditMessageText(
                query.Message.Chat.Id,
                query.Message.MessageId,
                result.Error.ToMessage(),
                replyMarkup: ReceiptHistoryKeyboard.CreateDetails(
                    receiptId,
                    1,
                    1,
                    origin,
                    Math.Max(1, originPage)),
                cancellationToken: ct);
            return;
        }

        var receipt = result.Value;
        var totalItemPages = ReceiptHistoryMessageFormatter.GetItemPageCount(receipt, ItemPageSize);
        var actualItemPage = Math.Clamp(itemPage, 1, totalItemPages);

        await bot.EditMessageText(
            query.Message.Chat.Id,
            query.Message.MessageId,
            ReceiptHistoryMessageFormatter.FormatDetails(receipt, actualItemPage, ItemPageSize),
            replyMarkup: ReceiptHistoryKeyboard.CreateDetails(
                receipt.Id,
                actualItemPage,
                totalItemPages,
                origin,
                Math.Max(1, originPage)),
            cancellationToken: ct);
    }
}
