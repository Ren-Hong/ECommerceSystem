namespace ECommerceSystem.Domain.Listings;

public enum CategoryIcon : byte
{
    Other, Camera, Electronics, Fashion, Home, Books, Sports,
    Toys, Gaming, Audio, Pets, Music, Beauty, Tools, Bags
}

public sealed record ListingCategory
{
    public const int MaxNameLength = 50;
    public Guid CategoryId { get; }
    public string Name { get; }
    public int SortOrder { get; }
    public CategoryIcon Icon { get; }
    public bool IsActive { get; }

    public ListingCategory(Guid categoryId, string name, int sortOrder, bool isActive, byte icon)
    {
        name = name.Trim();
        if (name.Length is 0 or > MaxNameLength || sortOrder < 0 || !Enum.IsDefined((CategoryIcon)icon))
            throw new ArgumentException("請輸入有效的分類名稱與顯示順序。");

        CategoryId = categoryId;
        Name = name;
        SortOrder = sortOrder;
        Icon = (CategoryIcon)icon;
        IsActive = isActive;
    }
}


