using ECommerceSystem.Application.Dtos;
using ECommerceSystem.Application.Abstractions.Persistence;
using ECommerceSystem.Application.Abstractions.Repositories;
using ECommerceSystem.Domain.Listings;

namespace ECommerceSystem.Application.Services;

public enum ListingResult { Saved, StoreRequired, NotFound, Conflict, InvalidCategory }

public sealed record MyListings(bool HasStore, IReadOnlyList<ManagedListing> Items);

public sealed class ListingService(IStoreRepository stores, IListingRepository listings, IListingImageRepository images,
    ICategoryRepository categories, IUnitOfWork work, TimeProvider clock)
{
    public async Task<MyListings> ListOwnedAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var store = await stores.FindByOwnerAsync(accountId, cancellationToken);
        return store is null
            ? new MyListings(false, [])
            : new MyListings(true, await listings.ListOwnedAsync(store.StoreId, cancellationToken));
    }

    public Task<MarketplacePage> ListPublishedAsync(MarketplaceSearch search, CancellationToken cancellationToken) =>
        listings.ListPublishedAsync(search, cancellationToken);

    public Task<MarketplaceListing?> FindPublishedAsync(Guid listingId, CancellationToken cancellationToken) =>
        listings.FindPublishedAsync(listingId, cancellationToken);

    public async Task<MyStoreDetails?> StorefrontAsync(Guid storeId, CancellationToken cancellationToken)
    {
        var store = await stores.FindByIdAsync(storeId, cancellationToken);
        return store is null ? null : new MyStoreDetails(store.Name, store.Description, store.StoreId);
    }

    public Task<ListingResult> PublishAsync(Guid accountId, Guid categoryId, string title, string? description,
        decimal price, int availableQuantity, CancellationToken cancellationToken) =>
        work.ExecuteInTransactionAsync(async ct =>
        {
            var store = await stores.FindByOwnerAsync(accountId, ct);
            if (store is null)
                return ListingResult.StoreRequired;
            if (!await categories.IsActiveAsync(categoryId, ct))
                return ListingResult.InvalidCategory;

            var listing = Listing.Publish(store.StoreId, categoryId, title, description, new Money(price), availableQuantity);
            await listings.AddAsync(listing, clock.GetUtcNow().UtcDateTime, ct);
            return ListingResult.Saved;
        }, cancellationToken);

    public Task<ListingResult> EditAsync(Guid accountId, Guid listingId, byte[] version, Guid categoryId,
        string title, string? description, decimal price, int availableQuantity, CancellationToken cancellationToken) =>
        work.ExecuteInTransactionAsync(async ct =>
        {
            if (!await categories.IsActiveAsync(categoryId, ct))
                return ListingResult.InvalidCategory;

            return await ChangeAsync(accountId, listingId, version, listing =>
            {
                if (!listing.CanEdit)
                    return false;

                listing.Edit(categoryId, title, description, new Money(price), availableQuantity, clock.GetUtcNow().UtcDateTime);
                return true;
            }, ct);
        }, cancellationToken);

    public Task<ListingResult> DelistAsync(Guid accountId, Guid listingId, byte[] version, CancellationToken cancellationToken) =>
        ChangeAsync(accountId, listingId, version, listing =>
        {
            if (listing.Status != ListingStatus.Listed)
                return false;

            listing.Delist(clock.GetUtcNow().UtcDateTime);
            return true;
        }, cancellationToken);

    public Task<ListingResult> RelistAsync(Guid accountId, Guid listingId, byte[] version, CancellationToken cancellationToken) =>
        work.ExecuteInTransactionAsync(ct => ChangeAsync(accountId, listingId, version, listing =>
        {
            if (listing.Status != ListingStatus.Delisted)
                return false;

            listing.Relist(clock.GetUtcNow().UtcDateTime);
            return true;
        }, ct, requireActiveCategory: true), cancellationToken);

    public Task<ListingResult> DeleteAsync(Guid accountId, Guid listingId, byte[] version, CancellationToken cancellationToken) =>
        work.ExecuteInTransactionAsync(async ct =>
        {
            var result = await ChangeAsync(accountId, listingId, version, listing =>
            {
                if (listing.Status != ListingStatus.Delisted)
                    return false;

                listing.Delete(clock.GetUtcNow().UtcDateTime);
                return true;
            }, ct);

            if (result == ListingResult.Saved)
                await images.RemoveAllForListingAsync(listingId, ct);

            return result;
        }, cancellationToken);

    private async Task<ListingResult> ChangeAsync(Guid accountId, Guid listingId, byte[] version,
        Func<Listing, bool> change, CancellationToken cancellationToken, bool requireActiveCategory = false)
    {
        var store = await stores.FindByOwnerAsync(accountId, cancellationToken);
        if (store is null)
            return ListingResult.NotFound;

        var current = await listings.FindOwnedAsync(store.StoreId, listingId, cancellationToken);
        if (current is null)
            return ListingResult.NotFound;
        if (!current.Version.AsSpan().SequenceEqual(version) || !change(current.Listing))
            return ListingResult.Conflict;

        if (requireActiveCategory && (current.Listing.CategoryId is not Guid categoryId ||
            !await categories.IsActiveAsync(categoryId, cancellationToken)))
            return ListingResult.InvalidCategory;

        return await listings.UpdateAsync(current.Listing, version, cancellationToken)
            ? ListingResult.Saved
            : ListingResult.Conflict;
    }
}





