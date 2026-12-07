namespace ECommerceSystem.Application.Dtos;

public sealed record MarketplaceSearch(Guid? StoreId, Guid? CategoryId, string? Keyword, string Sort, int Page, int PageSize);
