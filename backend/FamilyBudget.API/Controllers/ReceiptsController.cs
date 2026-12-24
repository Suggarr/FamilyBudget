using FamilyBudget.Application.Dtos.Common;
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

    public ReceiptsController(IReceiptService receiptService)
    {
        _receiptService = receiptService;
    }

    [HttpGet]
    public async Task<IActionResult> GetReceipts([FromQuery] PaginationRequest paginationRequest, CancellationToken ct = default)
    {
        var accountId = User?.FindFirst("sub")?.Value;
        if (!Guid.TryParse(accountId, out Guid accountIdResult))
        {
            return Unauthorized();
        }

        var page = await _receiptService
            .GetPageAsync(accountIdResult, paginationRequest.Page, paginationRequest.PageSize, ct);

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
    public async Task<IActionResult> GetReceiptByIdAsync(Guid id, CancellationToken ct = default)
    {
        var accountId = User?.FindFirst("sub")?.Value;
        if (!Guid.TryParse(accountId, out Guid accountIdResult))
        {
            return Unauthorized();
        }

        var receipt = await _receiptService.GetByIdAsync(accountIdResult, id, ct);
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
}