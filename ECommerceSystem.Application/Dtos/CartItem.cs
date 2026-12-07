namespace ECommerceSystem.Application.Dtos;

public sealed record CartItem(Guid ListingId, Guid SellerId, string StoreName, string Title, decimal Price, byte Status,
    byte[] Version, int Quantity, int AvailableQuantity, Guid? CoverImageId, Guid StoreId, bool StoreHasAvatar);
