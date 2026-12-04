namespace ECommerceSystem.Domain.Listings;

public enum ListingStatus : byte
{
    Listed = 1,
    Reserved = 2,
    Sold = 3,
    Delisted = 4,
    Deleted = 5
}

public sealed class Listing
{
    public const int MaxQuantity = 999999;
    public const int MaxTitleLength = 150;
    public const int MaxDescriptionLength = 4000;

    public Guid ListingId { get; }
    public Guid StoreId { get; }
    public Guid? CategoryId { get; private set; }
    public string Title { get; private set; }
    public string? Description { get; private set; }
    public int AvailableQuantity { get; private set; }
    public Money Price { get; private set; }
    public ListingStatus Status { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private Listing(Guid listingId, Guid storeId, Guid? categoryId, string title, string? description, Money price,
        ListingStatus status, DateTime? updatedAt, int availableQuantity)
    {
        ListingId = listingId;
        StoreId = storeId;
        CategoryId = categoryId;
        Title = title;
        Description = description;
        Price = price;
        AvailableQuantity = availableQuantity;
        Status = status;
        UpdatedAt = updatedAt;
    }

    public static Listing Publish(Guid storeId, Guid categoryId, string title, string? description, Money price, int availableQuantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(availableQuantity);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(availableQuantity, MaxQuantity);
        var details = Normalize(title, description);
        return new Listing(Guid.NewGuid(), storeId, categoryId, details.Title, details.Description, price, ListingStatus.Listed, null, availableQuantity);
    }

    public static Listing Restore(Guid id, Guid storeId, Guid? categoryId, string title, string? description,
        Money price, ListingStatus status, DateTime? updatedAt, int availableQuantity) =>
        new(id, storeId, categoryId, title, description, price, status, updatedAt, availableQuantity);

    public bool CanEdit => Status is ListingStatus.Listed or ListingStatus.Delisted or ListingStatus.Sold;

    public void Edit(Guid categoryId, string title, string? description, Money price, int availableQuantity, DateTime utcNow)
    {
        if (!CanEdit)
            throw new InvalidOperationException("已保留或已售出的商品無法修改。");

        var details = Normalize(title, description);
        CategoryId = categoryId;
        Title = details.Title;
        Description = details.Description;
        ArgumentOutOfRangeException.ThrowIfNegative(availableQuantity);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(availableQuantity, MaxQuantity);
        Price = price;
        AvailableQuantity = availableQuantity;
        if (Status == ListingStatus.Sold && availableQuantity > 0)
            Status = ListingStatus.Listed;
        UpdatedAt = utcNow;
    }

    public void Delist(DateTime utcNow)
    {
        if (Status != ListingStatus.Listed)
            throw new InvalidOperationException("只有上架中的商品可以下架。");

        Status = ListingStatus.Delisted;
        UpdatedAt = utcNow;
    }

    public void Relist(DateTime utcNow)
    {
        if (Status != ListingStatus.Delisted)
            throw new InvalidOperationException("只有已下架的商品可以重新上架。");

        Status = ListingStatus.Listed;
        UpdatedAt = utcNow;
    }

    public void Delete(DateTime utcNow)
    {
        if (Status != ListingStatus.Delisted)
            throw new InvalidOperationException("請先下架商品再刪除。");

        Status = ListingStatus.Deleted;
        UpdatedAt = utcNow;
    }

    private static (string Title, string? Description) Normalize(string title, string? description)
    {
        title = title.Trim();
        description = description?.Trim();

        if (title.Length is 0 or > MaxTitleLength)
            throw new ArgumentException("商品名稱需為 1 至 150 個字元。", nameof(title));
        if (description?.Length > MaxDescriptionLength)
            throw new ArgumentException("商品介紹最多 4000 個字元。", nameof(description));

        return (title, string.IsNullOrEmpty(description) ? null : description);
    }
}


