namespace ECommerceSystem.Domain.Listings;

public sealed record Money
{
    public const decimal MaximumAmount = 9999999999999999.99m;
    public decimal Amount { get; }
    public string Currency => "TWD";

    public Money(decimal amount)
    {
        if (amount < 0 || amount > MaximumAmount || decimal.Round(amount, 2) != amount)
            throw new ArgumentOutOfRangeException(nameof(amount), "價格須為非負數，且最多兩位小數。");

        Amount = amount;
    }
}
