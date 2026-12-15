using ECommerceSystem.Application.Dtos;
using Dapper;
using ECommerceSystem.Application.Abstractions.Persistence;
using ECommerceSystem.Application.Abstractions.Repositories;

namespace ECommerceSystem.Infrastructure.Repositories;

public sealed class ListingImageRepository(IUnitOfWork work) : IListingImageRepository
{
    public async Task<IReadOnlyList<Guid>?> ListAsync(Guid listingId, Guid actorId, CancellationToken ct)
    {
        var rows = await work.Connection.QueryAsync<ImageReference>(Command("""
            SELECT i.UIDIMAGEID AS ImageId
            FROM dbo.ECSLISTBL l
            JOIN dbo.ECSSTORTBL s ON s.UIDSTOREID = l.UIDSTOREID
            LEFT JOIN dbo.ECSLIMGTBL i ON i.UIDLISTINGID = l.UIDLISTINGID AND i.VARBIMAGE IS NOT NULL
            WHERE l.UIDLISTINGID = @ListingId AND (l.TINYSTATUS = 1 OR (l.TINYSTATUS <> 5 AND s.UIDOWNERACCTID = @ActorId))
            ORDER BY i.INTSORTORDER;
            """, new { listingId, actorId }, ct));
        var references = rows.AsList();
        return references.Count == 0 ? null : references.Where(row => row.ImageId.HasValue)
            .Select(row => row.ImageId!.Value).ToArray();
    }

    public Task<ListingImageContent?> ReadAsync(Guid imageId, Guid actorId, CancellationToken ct) =>
        work.Connection.QuerySingleOrDefaultAsync<ListingImageContent>(Command("""
            SELECT i.VCHMEDIATYPE AS MediaType, i.VARBIMAGE AS Content
            FROM dbo.ECSLIMGTBL i
            JOIN dbo.ECSLISTBL l ON l.UIDLISTINGID = i.UIDLISTINGID
            JOIN dbo.ECSSTORTBL s ON s.UIDSTOREID = l.UIDSTOREID
            WHERE i.UIDIMAGEID = @ImageId AND i.VARBIMAGE IS NOT NULL
                AND (l.TINYSTATUS = 1 OR (l.TINYSTATUS <> 5 AND s.UIDOWNERACCTID = @ActorId));
            """, new { imageId, actorId }, ct));

    public async Task<int?> LockNextPositionAsync(Guid listingId, Guid actorId, CancellationToken ct)
    {
        var owned = await work.Connection.ExecuteScalarAsync<int>(Command("""
            SELECT 1 FROM dbo.ECSLISTBL l WITH (UPDLOCK, HOLDLOCK)
            JOIN dbo.ECSSTORTBL s ON s.UIDSTOREID = l.UIDSTOREID
            WHERE l.UIDLISTINGID = @ListingId AND s.UIDOWNERACCTID = @ActorId AND l.TINYSTATUS IN (1, 4);
            """, new { listingId, actorId }, ct));
        if (owned != 1)
            return null;

        return await work.Connection.ExecuteScalarAsync<int?>(Command("""
            SELECT ISNULL(MAX(INTSORTORDER) + 1, 0)
            FROM dbo.ECSLIMGTBL WHERE UIDLISTINGID = @ListingId;
            """, new { listingId }, ct));
    }

    public Task AddAsync(Guid listingId, int position, ListingImageUpload image, CancellationToken ct)
    {
        var imageId = Guid.NewGuid();
        return work.Connection.ExecuteAsync(Command("""
            INSERT dbo.ECSLIMGTBL (UIDIMAGEID, UIDLISTINGID, NVCHSTORAGEKEY, INTSORTORDER, VCHMEDIATYPE, VARBIMAGE)
            VALUES (@ImageId, @ListingId, @StorageKey, @Position, @MediaType, @Content);
            """, new { imageId, listingId, StorageKey = imageId.ToString("N"), position, image.MediaType, image.Content }, ct));
    }

    public async Task<bool> RemoveAsync(Guid listingId, Guid imageId, Guid actorId, CancellationToken ct) =>
        await work.Connection.ExecuteAsync(Command("""
            DELETE i FROM dbo.ECSLIMGTBL i
            JOIN dbo.ECSLISTBL l ON l.UIDLISTINGID = i.UIDLISTINGID
            JOIN dbo.ECSSTORTBL s ON s.UIDSTOREID = l.UIDSTOREID
            WHERE i.UIDIMAGEID = @ImageId AND l.UIDLISTINGID = @ListingId
                AND s.UIDOWNERACCTID = @ActorId AND l.TINYSTATUS IN (1, 4);
            """, new { listingId, imageId, actorId }, ct)) == 1;

    public Task RemoveAllForListingAsync(Guid listingId, CancellationToken ct) =>
        work.Connection.ExecuteAsync(Command("""
            DELETE FROM dbo.ECSLIMGTBL WHERE UIDLISTINGID = @ListingId;
            """, new { listingId }, ct));

    public async Task SetOrderAsync(Guid listingId, IReadOnlyList<Guid> imageIds, int temporaryStart, CancellationToken ct)
    {
        const string update = """
            UPDATE dbo.ECSLIMGTBL SET INTSORTORDER = @Position
            WHERE UIDLISTINGID = @ListingId AND UIDIMAGEID = @ImageId;
            """;
        // Reuse the selected photos' slots so legacy rows without image content keep their positions.
        var positions = (await work.Connection.QueryAsync<int>(Command("""
            SELECT INTSORTORDER FROM dbo.ECSLIMGTBL
            WHERE UIDLISTINGID = @ListingId AND VARBIMAGE IS NOT NULL
            ORDER BY INTSORTORDER;
            """, new { listingId }, ct))).AsList();

        // Move the selected photos above the current range before assigning their final positions.
        for (var index = 0; index < imageIds.Count; index++)
            await work.Connection.ExecuteAsync(Command(update, new { listingId, ImageId = imageIds[index], Position = temporaryStart + index }, ct));

        for (var index = 0; index < imageIds.Count; index++)
            await work.Connection.ExecuteAsync(Command(update, new { listingId, ImageId = imageIds[index], Position = positions[index] }, ct));
    }

    private CommandDefinition Command(string sql, object parameters, CancellationToken ct) =>
        new(sql, parameters, transaction: work.Transaction, cancellationToken: ct);

    private sealed record ImageReference(Guid? ImageId);
}



