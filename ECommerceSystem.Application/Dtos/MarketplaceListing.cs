namespace ECommerceSystem.Application.Dtos;

public sealed record MarketplaceListing(Guid ListingId, string StoreName, string Title, string? Description, decimal Price, int AvailableQuantity, Guid SellerId, Guid StoreId, Guid? CoverImageId, Guid? CategoryId, bool StoreHasAvatar);
