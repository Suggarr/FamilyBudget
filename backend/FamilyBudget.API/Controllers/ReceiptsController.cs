using FamilyBudget.API.Authentication;
using FamilyBudget.Application.Dtos.Common;
using FamilyBudget.Application.Dtos.Receipts;
using FamilyBudget.Application.Interfaces;
using FamilyBudget.Core.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FamilyBudget.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ReceiptsController : ControllerBase
{
    private readonly IReceiptService _receiptService;
    private readonly IReceiptJobService _jobs;

    public ReceiptsController(IReceiptService receiptService, IReceiptJobService jobs)
    {
        _receiptService = receiptService;
        _jobs = jobs;
    }

    [HttpGet]
    public async Task<IActionResult> GetReceipts([FromQuery] PaginationRequest paginationRequest, CancellationToken ct = default)
    {
        if (!User.TryGetAccountId(out Guid accountId))
        {
            return Unauthorized();
        }

        var page = await _receiptService
            .GetPageAsync(accountId, paginationRequest.Page, paginationRequest.PageSize, ct);

        if (page.IsFailure)
        {
            return page.Error switch
            {
                ReceiptError.UserNotFound =>
                    NotFound("User not found."),

                ReceiptError.UserNotInFamily =>
                    Conflict("User not in family."),

                _ => StatusCode(500)
            };
        }

        return Ok(page.Value);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetReceiptById(Guid id, CancellationToken ct = default)
    {
        if (!User.TryGetAccountId(out Guid accountId))
        {
            return Unauthorized();
        }

        var receipt = await _receiptService.GetByIdAsync(accountId, id, ct);
        if (receipt.IsFailure)
        {
            return receipt.Error switch
            {
                ReceiptError.UserNotFound =>
                    NotFound("User not found."),

                ReceiptError.UserNotInFamily =>
                    Conflict("User not in family."),

                ReceiptError.ReceiptNotFound =>
                    NotFound("Receipt not found."),

                _ => StatusCode(500)
            };
        }

        return Ok(receipt.Value);
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<ReceiptJobDto>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> UploadReceipt(IFormFile file, CancellationToken ct = default)
    {
        if (!User.TryGetAccountId(out Guid accountId))
        {
            return Unauthorized();
        }

        await using var stream = file.OpenReadStream();
        var job = await _jobs.UploadAsync(accountId, stream, file.Length, ct);
        if (job.IsFailure)
        {
            return job.Error switch
            {
                ReceiptError.UserNotFound => NotFound("User not found."),
                ReceiptError.UserNotInFamily => Conflict("User not in family."),
                ReceiptError.EmptyImage => BadRequest("Empty image."),
                ReceiptError.ImageTooLarge => StatusCode(StatusCodes.Status413PayloadTooLarge),
                ReceiptError.UnsupportedImageFormat => StatusCode(StatusCodes.Status415UnsupportedMediaType),
                ReceiptError.QueueFull => StatusCode(StatusCodes.Status429TooManyRequests, "Receipt queue is full."),
                _ => StatusCode(500)
            };
        }

        return AcceptedAtAction(nameof(GetReceiptJob), new { jobId = job.Value.JobId }, job.Value);
    }

    [HttpGet("jobs/{jobId:guid}")]
    [ResponseCache(NoStore = true)]
    [ProducesResponseType<ReceiptJobDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReceiptJob(Guid jobId, CancellationToken ct = default)
    {
        if (!User.TryGetAccountId(out Guid accountId))
        {
            return Unauthorized();
        }

        var job = await _jobs.GetAsync(accountId, jobId, ct);
        return job is null ? NotFound() : Ok(job);
    }

    [HttpPost("{id:guid}/confirm")]
    public async Task<IActionResult> ConfirmReceiptAsync(Guid id,
        [FromBody] ConfirmReceiptRequest confirmReceiptRequest, CancellationToken ct = default)
    {
        if (!User.TryGetAccountId(out Guid accountId))
        {
            return Unauthorized();
        }

        var result = await _receiptService
            .ConfirmAsync(accountId, id, confirmReceiptRequest.Category, ct);
        if (result.IsFailure)
        {
            return result.Error switch
            {
                ReceiptError.UserNotFound =>
                    NotFound("User not found."),

                ReceiptError.UserNotInFamily =>
                    Conflict("User not in family."),

                ReceiptError.ReceiptNotFound =>
                    NotFound("Receipt not found."),

                ReceiptError.InvalidCategory =>
                    BadRequest("Invalid category."),

                ReceiptError.InvalidExpense =>
                    BadRequest("Invalid expense."),

                ReceiptError.NotEnoughFunds =>
                    Conflict("Insufficient funds."),

                ReceiptError.ReceiptConflict =>
                    Conflict("Unable to confirm the receipt. It may have already been processed."),

                _ => StatusCode(500)
            };
        }

        return StatusCode(StatusCodes.Status201Created, new
        {
            Id = result.Value
        });
    }
}
