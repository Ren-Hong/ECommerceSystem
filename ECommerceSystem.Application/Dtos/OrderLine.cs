namespace ECommerceSystem.Application.Dtos;

public sealed record OrderLine(Guid ListingId, string Title, decimal Price, int Quantity);
