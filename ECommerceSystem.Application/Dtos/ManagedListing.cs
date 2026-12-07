namespace ECommerceSystem.Application.Dtos;

public sealed record ManagedListing(Guid ListingId, string Title, string? Description, decimal Price, int AvailableQuantity,
    byte Status, byte[] Version, Guid? CoverImageId, Guid? CategoryId, int ImageCount, string? PreviewImageKeys);
