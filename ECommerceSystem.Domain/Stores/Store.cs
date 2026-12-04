namespace ECommerceSystem.Domain.Stores;

public sealed class Store
{
    public const int MaxNameLength = 100;
    public const int MaxDescriptionLength = 2000;

    public Guid StoreId { get; }
    public Guid OwnerAccountId { get; }
    public string Name { get; private set; }
    public string? Description { get; private set; }
    public DateTime CreatedAt { get; }
    public DateTime? UpdatedAt { get; private set; }

    private Store(Guid storeId, Guid ownerAccountId, string name, string? description,
        DateTime createdAt, DateTime? updatedAt)
    {
        StoreId = storeId;
        OwnerAccountId = ownerAccountId;
        Name = name;
        Description = description;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    public static Store Create(Guid ownerAccountId, string name, string? description, DateTime utcNow)
    {
        if (ownerAccountId == Guid.Empty)
            throw new ArgumentException("賣場必須有擁有者。", nameof(ownerAccountId));

        var details = NormalizeDetails(name, description);
        return new Store(Guid.NewGuid(), ownerAccountId, details.Name, details.Description, utcNow, null);
    }

    public void Edit(Guid actorAccountId, string name, string? description, DateTime utcNow)
    {
        if (actorAccountId != OwnerAccountId)
            throw new InvalidOperationException("只有擁有者可以編輯賣場。");

        var details = NormalizeDetails(name, description);
        Name = details.Name;
        Description = details.Description;
        UpdatedAt = utcNow;
    }

    private static (string Name, string? Description) NormalizeDetails(string name, string? description)
    {
        var trimmedName = name.Trim();
        var trimmedDescription = description?.Trim();

        if (trimmedName.Length is 0 or > MaxNameLength)
            throw new ArgumentException("賣場名稱需為 1 至 100 個字元。", nameof(name));
        if (trimmedDescription?.Length > MaxDescriptionLength)
            throw new ArgumentException("賣場介紹最多 2000 個字元。", nameof(description));

        return (trimmedName, string.IsNullOrEmpty(trimmedDescription) ? null : trimmedDescription);
    }
}
