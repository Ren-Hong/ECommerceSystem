using ECommerceSystem.Application.Dtos;
using Dapper;
using ECommerceSystem.Application.Abstractions.Persistence;
using ECommerceSystem.Application.Abstractions.Repositories;

namespace ECommerceSystem.Infrastructure.Repositories;

public sealed class StoreImageRepository(IUnitOfWork work) : IStoreImageRepository
{
    public Task<StoreImageAvailability?> FindAvailabilityAsync(Guid storeId, CancellationToken ct) =>
        work.Connection.QuerySingleOrDefaultAsync<StoreImageAvailability>(Command("""
            SELECT CAST(CASE WHEN VARBAVATAR IS NULL THEN 0 ELSE 1 END AS bit) AS HasAvatar,
                   CAST(CASE WHEN VARBCOVER IS NULL THEN 0 ELSE 1 END AS bit) AS HasCover
            FROM dbo.ECSSTORTBL WHERE UIDSTOREID = @StoreId;
            """, new { storeId }, ct));

    public Task<StoreImage?> ReadAsync(Guid storeId, StoreImageSlot slot, CancellationToken ct)
    {
        var (bytes, mediaType) = Columns(slot);
        var sql = $"""
            SELECT {mediaType} AS MediaType, {bytes} AS Content
            FROM dbo.ECSSTORTBL WHERE UIDSTOREID = @StoreId AND {bytes} IS NOT NULL;
            """;
        return work.Connection.QuerySingleOrDefaultAsync<StoreImage>(Command(sql, new { storeId }, ct));
    }

    public async Task<bool> SaveAsync(Guid storeId, Guid ownerId, StoreImageSlot slot, StoreImage? image, CancellationToken ct)
    {
        var (bytes, mediaType) = Columns(slot);
        var sql = $"""
            UPDATE dbo.ECSSTORTBL
            SET {bytes} = @Content, {mediaType} = @MediaType, DTMUPDATEDAT = SYSUTCDATETIME()
            WHERE UIDSTOREID = @StoreId AND UIDOWNERACCTID = @OwnerId;
            """;
        var parameters = new { storeId, ownerId, Content = image?.Content, MediaType = image?.MediaType };
        return await work.Connection.ExecuteAsync(Command(sql, parameters, ct)) == 1;
    }

    private static (string Content, string MediaType) Columns(StoreImageSlot slot) => slot switch
    {
        StoreImageSlot.Avatar => ("VARBAVATAR", "VCHAVATARMEDIATYPE"),
        StoreImageSlot.Cover => ("VARBCOVER", "VCHCOVERMEDIATYPE"),
        _ => throw new ArgumentOutOfRangeException(nameof(slot))
    };

    private CommandDefinition Command(string sql, object parameters, CancellationToken ct) =>
        new(sql, parameters, transaction: work.Transaction, cancellationToken: ct);
}
