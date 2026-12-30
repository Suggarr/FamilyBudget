using CSharpFunctionalExtensions;
using FamilyBudget.Core.Enums;

namespace FamilyBudget.Application.Validation;

public static class ReceiptImageValidator
{
    public const int MaxReceiptImageBytes = 20 * 1024 * 1024;

    public static ReceiptError? ValidateSize(long? size) => size switch
    {
        <= 0 => ReceiptError.EmptyImage,
        > MaxReceiptImageBytes => ReceiptError.ImageTooLarge,
        _ => null
    };

    public static Result<string, ReceiptError> Validate(ReadOnlySpan<byte> bytes)
    {
        if (ValidateSize(bytes.Length) is { } error)
            return error;

        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            return "image/jpeg";

        if (bytes.Length >= 8 &&
            bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 &&
            bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
            return "image/png";

        if (bytes.Length >= 12 &&
            bytes[0] == (byte)'R' && bytes[1] == (byte)'I' && bytes[2] == (byte)'F' && bytes[3] == (byte)'F' &&
            bytes[8] == (byte)'W' && bytes[9] == (byte)'E' && bytes[10] == (byte)'B' && bytes[11] == (byte)'P')
            return "image/webp";

        return ReceiptError.UnsupportedImageFormat;
    }
}
