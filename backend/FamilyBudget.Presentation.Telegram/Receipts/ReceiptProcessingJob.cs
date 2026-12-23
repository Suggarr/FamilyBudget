using FamilyBudget.Application.Dtos.Receipts;

namespace FamilyBudget.Presentation.Telegram.Receipts;

public sealed record ReceiptProcessingJob(
    long ChatId,
    CreateReceiptDto Receipt);
