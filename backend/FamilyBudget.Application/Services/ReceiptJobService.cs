using System.Threading.Channels;
using AutoMapper;
using CSharpFunctionalExtensions;
using FamilyBudget.Application.Dtos.Receipts;
using FamilyBudget.Application.Exceptions;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Application.Validation;
using FamilyBudget.Core.Enums;
using FamilyBudget.Core.Interfaces;
using FamilyBudget.Core.Models;
using Microsoft.Extensions.Logging;

namespace FamilyBudget.Application.Services;

public sealed class ReceiptJobService : IReceiptJobService
{
    private readonly IReceiptJobRepository _jobs;
    private readonly IUserRepository _users;
    private readonly ChannelWriter<Guid> _queue;
    private readonly IReceiptImageStore _images;
    private readonly ITelegramReceiptGateway _telegram;
    private readonly IReceiptParser _parser;
    private readonly IReceiptNotifier _notifier;
    private readonly IMapper _mapper;
    private readonly ILogger<ReceiptJobService> _logger;

    public ReceiptJobService(
        IReceiptJobRepository jobs,
        IUserRepository users,
        ChannelWriter<Guid> queue,
        IReceiptImageStore images,
        ITelegramReceiptGateway telegram,
        IReceiptParser parser,
        IReceiptNotifier notifier,
        IMapper mapper,
        ILogger<ReceiptJobService> logger)
    {
        _jobs = jobs;
        _users = users;
        _queue = queue;
        _images = images;
        _telegram = telegram;
        _parser = parser;
        _notifier = notifier;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<Result<ReceiptJobDto, ReceiptError>> UploadAsync(
        Guid accountId, Stream image, long size, CancellationToken ct)
    {
        if (ReceiptImageValidator.ValidateSize(size) is { } error)
            return error;

        var header = new byte[Math.Min(size, 12)];
        await image.ReadExactlyAsync(header, ct);
        image.Position = 0;
        var format = ReceiptImageValidator.Validate(header);
        if (format.IsFailure)
            return format.Error;

        var user = await _users.GetByIdAsync(accountId, ct);
        if (user is null)
            return ReceiptError.UserNotFound;
        if (user.FamilyId is null)
            return ReceiptError.UserNotInFamily;

        var job = new ReceiptJob(Guid.NewGuid(), user.Id, user.FamilyId.Value);
        var accepted = false;
        try
        {
            await _images.SaveAsync(job.Id, image, ct);
            accepted = await EnqueueAsync(job, ct);
            if (!accepted)
                return ReceiptError.QueueFull;

            return ToDto(job);
        }
        finally
        {
            if (!accepted)
                _images.Delete(job.Id);
        }
    }

    public Task<bool> EnqueueTelegramAsync(
        Guid userId, Guid familyId, long chatId, string fileId, long? size, CancellationToken ct) =>
        EnqueueAsync(new ReceiptJob(Guid.NewGuid(), userId, familyId, chatId, fileId, size), ct);

    private async Task<bool> EnqueueAsync(ReceiptJob job, CancellationToken ct)
    {
        if (!await _jobs.TryAddAsync(job, ct))
            return false;

        _queue.TryWrite(job.Id);
        return true;
    }

    public async Task<ReceiptJobDto?> GetAsync(Guid accountId, Guid jobId, CancellationToken ct)
    {
        var job = await _jobs.GetForUserAsync(jobId, accountId, ct);
        return job is null ? null : ToDto(job);
    }

    private static ReceiptJobDto ToDto(ReceiptJob job) =>
        new(job.Id, job.Status.ToString(), job.ReceiptId, job.Error?.ToString());

    public async Task ProcessAsync(Guid jobId, CancellationToken ct)
    {
        var job = await _jobs.TryStartAsync(jobId, ct);
        if (job is null)
            return;

        await TryNotifyJobUpdatedAsync(job.UserId, ToDto(job), ct);

        Result<ReceiptDto, ReceiptError> result;
        ReceiptAmountsValidationException? details = null;
        try
        {
            result = await RecognizeAsync(job, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Receipt job {JobId} failed", job.Id);
            details = ex as ReceiptAmountsValidationException;
            result = ex switch
            {
                ReceiptAmountsValidationException => ReceiptError.ReceiptAmountsMismatch,
                OperationCanceledException => ReceiptError.RecognitionTimeout,
                HttpRequestException => ReceiptError.RecognitionUnavailable,
                IOException => ReceiptError.ImageUnavailable,
                InvalidOperationException or System.Text.Json.JsonException => ReceiptError.RecognitionFailed,
                _ => ReceiptError.ProcessingFailed
            };
        }

        if (result.IsFailure && !await _jobs.TryFailAsync(job.Id, result.Error, ct))
            return;

        if (job.ChatId is null)
            _images.Delete(job.Id);

        var finishedJob = result.IsSuccess
            ? job with { Status = ReceiptJobStatus.Completed, ReceiptId = result.Value.Id }
            : job with { Status = ReceiptJobStatus.Failed, Error = result.Error };

        await TryNotifyJobUpdatedAsync(job.UserId, ToDto(finishedJob), ct);

        if (job.ChatId is not long chatId)
            return;

        if (result.IsSuccess)
            await _telegram.SendReceiptAsync(chatId, result.Value, ct);
        else
            await _telegram.SendFailureAsync(chatId, result.Error, details, ct);
    }

    private async Task<Result<ReceiptDto, ReceiptError>> RecognizeAsync(ReceiptJob job, CancellationToken ct)
    {
        byte[] bytes;
        if (job.FileId is not null)
        {
            var download = await _telegram.DownloadAsync(job.FileId, job.FileSize, ct);
            if (download.IsFailure)
                return download.Error;
            bytes = download.Value;
        }
        else
        {
            bytes = await _images.ReadAsync(job.Id, ct);
        }

        var format = ReceiptImageValidator.Validate(bytes);
        if (format.IsFailure)
            return format.Error;

        var dto = new CreateReceiptDto(job.FamilyId, job.UserId, job.FileId ?? job.Id.ToString(), bytes, format.Value);
        var receipt = await ParseReceiptAsync(dto, ct);
        var result = _mapper.Map<ReceiptDto>(receipt);
        if (!await _jobs.TryCompleteAsync(job.Id, receipt, ct))
            return ReceiptError.UserNotInFamily;

        return result;
    }

    private async Task<Receipt> ParseReceiptAsync(CreateReceiptDto dto,
        CancellationToken ct = default)
    {
        var parsed = await _parser.ParseAsync(dto.ImageBytes, dto.MediaType, ct);
        var items = new List<ReceiptItem>();

        foreach (var parsedItem in parsed.Items)
        {
            if (Math.Abs(parsedItem.Quantity * parsedItem.UnitPrice - parsedItem.DiscountAmount - parsedItem.TotalAmount) > 0.1m)
            {
                throw new ReceiptAmountsValidationException(
                    $"Не сошлась сумма позиции «{parsedItem.Name}».",
                    parsed);
            }

            var itemResult = ReceiptItem.Create(
                Guid.NewGuid(),
                parsedItem.Name,
                parsedItem.Quantity,
                parsedItem.UnitPrice,
                parsedItem.DiscountAmount,
                parsedItem.TotalAmount);

            if (itemResult.IsFailure)
                throw new InvalidOperationException(itemResult.Error);

            items.Add(itemResult.Value);
        }

        var itemsTotal = items.Sum(item => item.TotalAmount);
        if (Math.Abs(itemsTotal - parsed.TotalAmount) > 0.1m &&
            Math.Abs(itemsTotal - parsed.Subtotal) > 0.1m)
        {
            throw new ReceiptAmountsValidationException(
                "Сумма распознанных позиций не совпала с итогами чека.",
                parsed);
        }

        var receiptResult = Receipt.Create(
            Guid.NewGuid(),
            dto.FamilyId,
            dto.UserId,
            parsed.MerchantName,
            parsed.PurchasedAt,
            parsed.Subtotal,
            parsed.DiscountAmount,
            parsed.TaxAmount,
            parsed.TotalAmount,
            parsed.Currency,
            dto.SourceFileId,
            parsed.RawResponse,
            items);

        if (receiptResult.IsFailure)
            throw new InvalidOperationException(receiptResult.Error);

        return receiptResult.Value;
    }

    private async Task TryNotifyJobUpdatedAsync(Guid accountId, ReceiptJobDto job,
        CancellationToken ct = default)
    {
        try
        {
            await _notifier.NotifyJobUpdatedAsync(accountId, job, ct);
        }
        catch (Exception exception) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning(exception,
                "Failed to notify user about receipt job {JobId}", job.JobId);
        }
    }
}
