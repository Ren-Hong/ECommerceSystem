using Dapper;
using ECommerceSystem.Application.Abstractions.Persistence;
using ECommerceSystem.Application.Abstractions.Repositories;
using ECommerceSystem.Domain.Stores;
using Microsoft.Data.SqlClient;

namespace ECommerceSystem.Infrastructure.Repositories;

public sealed class StoreRepository(IUnitOfWork unitOfWork) : IStoreRepository
{
    public Task<Store?> FindByOwnerAsync(Guid ownerAccountId, CancellationToken cancellationToken) =>
        FindAsync("UIDOWNERACCTID", ownerAccountId, cancellationToken);

    public Task<Store?> FindByIdAsync(Guid storeId, CancellationToken cancellationToken) =>
        FindAsync("UIDSTOREID", storeId, cancellationToken);

    private Task<Store?> FindAsync(string idColumn, Guid id, CancellationToken cancellationToken)
    {
        var sql = $"""
            SELECT UIDSTOREID AS StoreId, UIDOWNERACCTID AS OwnerAccountId,
                   NVCHNAME AS Name, NVCHDESCRIPTION AS Description,
                   DTMCREATEDAT AS CreatedAt, DTMUPDATEDAT AS UpdatedAt
            FROM dbo.ECSSTORTBL
            WHERE {idColumn} = @Id;
            """;
        var command = new CommandDefinition(sql, new { id },
            transaction: unitOfWork.Transaction, cancellationToken: cancellationToken);
        return unitOfWork.Connection.QuerySingleOrDefaultAsync<Store>(command);
    }

    public async Task<bool> TryAddAsync(Store store, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.ECSSTORTBL (UIDSTOREID, UIDOWNERACCTID, NVCHNAME, NVCHDESCRIPTION, DTMCREATEDAT)
            VALUES (@StoreId, @OwnerAccountId, @Name, @Description, @CreatedAt);
            """;
        var command = new CommandDefinition(sql, store,
            transaction: unitOfWork.Transaction, cancellationToken: cancellationToken);
        try
        {
            return await unitOfWork.Connection.ExecuteAsync(command) == 1;
        }
        catch (SqlException exception) when (exception.Number == 2627 &&
            exception.Message.Contains("UQ_ECSSTORTBL_OWNER", StringComparison.Ordinal))
        {
            return false;
        }
    }

    public async Task<bool> UpdateAsync(Store store, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.ECSSTORTBL
            SET NVCHNAME = @Name, NVCHDESCRIPTION = @Description, DTMUPDATEDAT = @UpdatedAt
            WHERE UIDSTOREID = @StoreId AND UIDOWNERACCTID = @OwnerAccountId;
            """;
        var command = new CommandDefinition(sql, store,
            transaction: unitOfWork.Transaction, cancellationToken: cancellationToken);
        return await unitOfWork.Connection.ExecuteAsync(command) == 1;
    }
}

