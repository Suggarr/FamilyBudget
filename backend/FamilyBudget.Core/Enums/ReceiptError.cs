namespace FamilyBudget.Core.Enums;

public enum ReceiptError
{
    UserNotFound,
    UserNotInFamily,
    ReceiptNotFound,
    InvalidCategory,
    InvalidExpense,
    NotEnoughFunds,
    ReceiptConflict,
    EmptyImage,
    ImageTooLarge,
    UnsupportedImageFormat,
    ReceiptAmountsMismatch,
    RecognitionFailed,
    RecognitionTimeout,
    RecognitionUnavailable,
    QueueFull,
    ImageUnavailable,
    ProcessingFailed
}
