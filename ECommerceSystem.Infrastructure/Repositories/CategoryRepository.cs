using Dapper;
using ECommerceSystem.Application.Abstractions.Persistence;
using ECommerceSystem.Application.Abstractions.Repositories;
using ECommerceSystem.Domain.Listings;
using Microsoft.Data.SqlClient;

namespace ECommerceSystem.Infrastructure.Repositories;

public sealed class CategoryRepository(IUnitOfWork work) : ICategoryRepository
{
    public async Task<IReadOnlyList<ListingCategory>> ListAsync(bool activeOnly, CancellationToken ct, Guid? storeId = null) =>
        (await work.Connection.QueryAsync<ListingCategory>(Command("""
            SELECT UIDCATID AS CategoryId, NVCHNAME AS Name, INTSORTORDER AS SortOrder, BITISACTIVE AS IsActive, TINYICON AS Icon
            FROM dbo.ECSCATGTBL c WHERE (@ActiveOnly = 0 OR BITISACTIVE = 1)
              AND (@StoreId IS NULL OR EXISTS (
                  SELECT 1 FROM dbo.ECSLISTBL l
                  WHERE l.UIDCATID = c.UIDCATID AND l.UIDSTOREID = @StoreId AND l.TINYSTATUS = 1
              ))
            ORDER BY INTSORTORDER, NVCHNAME;
            """, new { activeOnly, storeId }, ct))).AsList();

    public Task<bool> IsActiveAsync(Guid categoryId, CancellationToken ct) =>
        work.Connection.ExecuteScalarAsync<bool>(Command("""
            SELECT BITISACTIVE FROM dbo.ECSCATGTBL WITH (HOLDLOCK) WHERE UIDCATID = @CategoryId;
            """, new { categoryId }, ct));

    public async Task<bool> SaveAsync(ListingCategory category, bool create, CancellationToken ct)
    {
        const string insert = """
            INSERT dbo.ECSCATGTBL (UIDCATID, NVCHNAME, INTSORTORDER, BITISACTIVE, TINYICON)
            VALUES (@CategoryId, @Name, @SortOrder, @IsActive, @Icon);
            """;
        const string update = """
            UPDATE dbo.ECSCATGTBL SET NVCHNAME = @Name, INTSORTORDER = @SortOrder, BITISACTIVE = @IsActive, TINYICON = @Icon
            WHERE UIDCATID = @CategoryId;
            """;
        try
        {
            return await work.Connection.ExecuteAsync(Command(create ? insert : update, category, ct)) == 1;
        }
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            return false;
        }
    }

    private CommandDefinition Command(string sql, object parameters, CancellationToken ct) =>
        new(sql, parameters, transaction: work.Transaction, cancellationToken: ct);
}


