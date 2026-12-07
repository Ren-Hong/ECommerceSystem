using ECommerceSystem.Application.Dtos;
using ECommerceSystem.Application.Abstractions.Persistence;
using ECommerceSystem.Application.Abstractions.Repositories;

namespace ECommerceSystem.Application.Services;

public sealed class ListingImageService(IListingImageRepository images, IUnitOfWork work)
{
    public const int MaxImageBytes = 4 * 1024 * 1024;

    public Task<IReadOnlyList<Guid>?> ListAsync(Guid listing, Guid actor, CancellationToken ct) =>
        images.ListAsync(listing, actor, ct);

    public Task<ListingImageContent?> ReadAsync(Guid image, Guid actor, CancellationToken ct) =>
        images.ReadAsync(image, actor, ct);

    public Task<bool> AddAsync(Guid listing, Guid actor, IReadOnlyList<ListingImageUpload> uploads, CancellationToken ct) =>
        work.ExecuteInTransactionAsync(async token =>
        {
            var position = await images.LockNextPositionAsync(listing, actor, token);
            if (position is null)
                return false;

            for (var index = 0; index < uploads.Count; index++)
                await images.AddAsync(listing, position.Value + index, uploads[index], token);

            return true;
        }, ct);

    public Task<bool> RemoveAsync(Guid listing, Guid image, Guid actor, CancellationToken ct) =>
        work.ExecuteInTransactionAsync(async token =>
            await images.LockNextPositionAsync(listing, actor, token) is not null &&
            await images.RemoveAsync(listing, image, actor, token), ct);

    public Task<bool> ReorderAsync(Guid listing, Guid actor, IReadOnlyList<Guid> originalOrder,
        IReadOnlyList<Guid> imageIds, CancellationToken ct) =>
        work.ExecuteInTransactionAsync(async token =>
        {
            var temporaryStart = await images.LockNextPositionAsync(listing, actor, token);
            if (temporaryStart is null)
                return false;

            var currentOrder = await images.ListAsync(listing, actor, token);
            if (currentOrder is null || !currentOrder.SequenceEqual(originalOrder) ||
                currentOrder.Count != imageIds.Count || !currentOrder.ToHashSet().SetEquals(imageIds))
                return false;

            if (!currentOrder.SequenceEqual(imageIds))
                await images.SetOrderAsync(listing, imageIds, temporaryStart.Value, token);

            return true;
        }, ct);
}


