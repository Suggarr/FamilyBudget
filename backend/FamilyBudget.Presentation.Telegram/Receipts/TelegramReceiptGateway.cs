using CSharpFunctionalExtensions;
using FamilyBudget.Application.Dtos.Receipts;
using FamilyBudget.Application.Exceptions;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Application.Validation;
using FamilyBudget.Core.Enums;
using FamilyBudget.Presentation.Telegram.Extensions;
using FamilyBudget.Presentation.Telegram.Keyboards;
using Microsoft.Extensions.Logging;
using Telegram.Bot;

namespace FamilyBudget.Presentation.Telegram.Receipts;

internal sealed class TelegramReceiptGateway(
    ITelegramBotClient bot, ILogger<TelegramReceiptGateway> logger) : ITelegramReceiptGateway
{
    public async Task SendReceiptAsync(long chatId, ReceiptDto receipt, CancellationToken ct)
    {
        try
        {
            await bot.SendMessage(chatId, ReceiptMessageFormatter.Format(receipt),
                replyMarkup: KeyboardFactory.ReceiptCategories(receipt.Id), cancellationToken: ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Cannot send saved receipt {ReceiptId} to Telegram", receipt.Id);
        }
    }

    public Task SendFailureAsync(long chatId, ReceiptError error, ReceiptAmountsValidationException? details,
        CancellationToken ct)
    {
        var message = details is not null ? ReceiptMessageFormatter.FormatValidationFailure(details) : error.ToMessage();
        return NotifyFailureAsync(chatId, message, ct);
    }

    public async Task<Result<byte[], ReceiptError>> DownloadAsync(string fileId, long? fileSize,
        CancellationToken cancellationToken)
    {
        try
        {
            return await DownloadFileAsync(fileId, fileSize, cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Receipt download failed");
            return ReceiptError.ImageUnavailable;
        }
    }

    private async Task<Result<byte[], ReceiptError>> DownloadFileAsync(string fileId, long? fileSize,
        CancellationToken cancellationToken)
    {
        var file = await bot.GetFile(fileId, cancellationToken);
        var size = file.FileSize ?? fileSize;
        if (ReceiptImageValidator.ValidateSize(size) is { } error)
            return error;

        if (string.IsNullOrWhiteSpace(file.FilePath))
            throw new InvalidDataException("Telegram did not return the receipt file path.");

        // A stream over an existing array cannot grow beyond the download limit.
        var buffer = new byte[(int)(size ?? ReceiptImageValidator.MaxReceiptImageBytes)];
        using var image = new MemoryStream(buffer);
        image.SetLength(0);
        try
        {
            await bot.DownloadFile(file.FilePath, image, cancellationToken);
        }
        catch (Exception ex) when (buffer.Length == ReceiptImageValidator.MaxReceiptImageBytes &&
                                   ex.GetBaseException() is NotSupportedException)
        {
            return ReceiptError.ImageTooLarge;
        }

        var length = (int)image.Length;
        if (size.HasValue && length != size.Value)
            throw new InvalidDataException("Incomplete receipt image download.");

        return length == buffer.Length ? buffer : buffer[..length];
    }

    private async Task NotifyFailureAsync(
        long chatId, string message, CancellationToken cancellationToken)
    {
        try
        {
            const int telegramMessageLimit = 4000;
            var remainingMessage = message;

            while (remainingMessage.Length > telegramMessageLimit)
            {
                var splitIndex = remainingMessage.LastIndexOf('\n', telegramMessageLimit);
                if (splitIndex <= 0)
                    splitIndex = telegramMessageLimit;

                await bot.SendMessage(
                    chatId,
                    remainingMessage[..splitIndex],
                    cancellationToken: cancellationToken);

                remainingMessage = remainingMessage[splitIndex..].TrimStart('\r', '\n');
            }

            if (remainingMessage.Length > 0)
                await bot.SendMessage(
                    chatId,
                    remainingMessage,
                    replyMarkup: KeyboardFactory.ExpenseInputOptions(),
                    cancellationToken: cancellationToken);
        }
        catch (Exception notificationException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(
                notificationException,
                "Failed to notify chat {ChatId} about receipt processing error",
                chatId);
        }
    }
}
