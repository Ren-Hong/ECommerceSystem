using ECommerceSystem.Application.Abstractions.Repositories;
using ECommerceSystem.Domain.Listings;

namespace ECommerceSystem.Application.Services;

public sealed class CategoryService(ICategoryRepository categories)
{
    public Task<IReadOnlyList<ListingCategory>> ListAsync(bool activeOnly, CancellationToken ct, Guid? storeId = null) =>
        categories.ListAsync(activeOnly, ct, storeId);

    public Task<bool> SaveAsync(Guid? id, string name, int sortOrder, bool active, byte icon, CancellationToken ct) =>
        categories.SaveAsync(new ListingCategory(id ?? Guid.NewGuid(), name, sortOrder, active, icon), id is null, ct);
}


