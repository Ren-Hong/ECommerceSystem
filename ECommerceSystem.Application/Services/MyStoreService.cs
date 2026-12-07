using ECommerceSystem.Application.Dtos;
using ECommerceSystem.Application.Abstractions.Repositories;
using ECommerceSystem.Domain.Stores;

namespace ECommerceSystem.Application.Services;

public sealed record MyStoreDetails(string Name, string? Description, Guid StoreId);

public sealed class MyStoreService(IStoreRepository stores, IStoreImageRepository images, TimeProvider clock)
{
    public Task<StoreImageAvailability?> FindImagesAsync(Guid storeId, CancellationToken ct) =>
        images.FindAvailabilityAsync(storeId, ct);

    public Task<StoreImage?> ReadImageAsync(Guid storeId, StoreImageSlot slot, CancellationToken ct) =>
        images.ReadAsync(storeId, slot, ct);

    public Task<bool> SaveImageAsync(Guid storeId, Guid ownerId, StoreImageSlot slot, StoreImage? image, CancellationToken ct) =>
        images.SaveAsync(storeId, ownerId, slot, image, ct);

    public async Task<MyStoreDetails?> FindAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var store = await stores.FindByOwnerAsync(accountId, cancellationToken);
        return store is null ? null : new MyStoreDetails(store.Name, store.Description, store.StoreId);
    }

    public Task<bool> CreateAsync(Guid accountId, string name, string? description, CancellationToken cancellationToken)
    {
        var store = Store.Create(accountId, name, description, clock.GetUtcNow().UtcDateTime);
        return stores.TryAddAsync(store, cancellationToken);
    }

    public async Task<bool> EditAsync(Guid accountId, string name, string? description, CancellationToken cancellationToken)
    {
        var store = await stores.FindByOwnerAsync(accountId, cancellationToken);
        if (store is null)
            return false;

        store.Edit(accountId, name, description, clock.GetUtcNow().UtcDateTime);
        return await stores.UpdateAsync(store, cancellationToken);
    }
}


