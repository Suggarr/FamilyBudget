namespace FamilyBudget.Core.Constants;

public static class FinanceConstants
{
    public static readonly DateTime MinAllowableDate =
        new(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    public const decimal MAX_AMOUNT = 9999999999999999.99m;

}