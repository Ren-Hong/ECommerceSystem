namespace ECommerceSystem.Application.Dtos;

public sealed record MarketplacePage(IReadOnlyList<MarketplaceListing> Items, long Total);
