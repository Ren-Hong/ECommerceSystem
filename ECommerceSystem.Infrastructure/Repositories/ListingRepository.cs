using ECommerceSystem.Application.Dtos;
using Dapper;
using ECommerceSystem.Application.Abstractions.Persistence;
using ECommerceSystem.Application.Abstractions.Repositories;
using ECommerceSystem.Domain.Listings;

namespace ECommerceSystem.Infrastructure.Repositories;

public sealed class ListingRepository(IUnitOfWork unitOfWork) : IListingRepository
{
    public async Task<IReadOnlyList<ManagedListing>> ListOwnedAsync(Guid storeId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT UIDLISTINGID AS ListingId, NVCHTITLE AS Title, NVCHDESCRIPTION AS Description,
                   DECPRICE AS Price, INTAVAILABLEQTY AS AvailableQuantity, TINYSTATUS AS Status, RVROWVERSION AS Version, media.CoverImageId, l.UIDCATID AS CategoryId,
                   COALESCE(media.ImageCount, 0) AS ImageCount, media.PreviewImageKeys
            FROM dbo.ECSLISTBL l
            OUTER APPLY (
                SELECT CONVERT(uniqueidentifier, MAX(CASE WHEN p.Position = 1 THEN p.ImageKey END)) AS CoverImageId,
                       COUNT(*) AS ImageCount,
                       STRING_AGG(CONVERT(varchar(max), p.ImageKey), ',') WITHIN GROUP (ORDER BY p.Position) AS PreviewImageKeys
                FROM (
                    SELECT CONVERT(varchar(36), i.UIDIMAGEID) AS ImageKey,
                           ROW_NUMBER() OVER (ORDER BY i.INTSORTORDER) AS Position
                    FROM dbo.ECSLIMGTBL i
                    WHERE i.UIDLISTINGID = l.UIDLISTINGID AND i.VARBIMAGE IS NOT NULL
                ) p
            ) media
            WHERE TINYSTATUS <> 5 AND UIDSTOREID = @StoreId
            ORDER BY DTMCREATEDAT DESC, UIDLISTINGID DESC;
            """;
        return (await unitOfWork.Connection.QueryAsync<ManagedListing>(Command(sql, new { storeId }, cancellationToken))).AsList();
    }

    private const string ListingSource = """
            FROM dbo.ECSLISTBL l
            JOIN dbo.ECSSTORTBL s ON s.UIDSTOREID = l.UIDSTOREID
            """;

    private const string PublishedProjection = """
            SELECT l.UIDLISTINGID AS ListingId, s.NVCHNAME AS StoreName, l.NVCHTITLE AS Title,
                   l.NVCHDESCRIPTION AS Description, l.DECPRICE AS Price, INTAVAILABLEQTY AS AvailableQuantity, s.UIDOWNERACCTID AS SellerId, l.UIDSTOREID AS StoreId,
                   cover.UIDIMAGEID AS CoverImageId, l.UIDCATID AS CategoryId,
                   CAST(CASE WHEN s.VARBAVATAR IS NULL THEN 0 ELSE 1 END AS bit) AS StoreHasAvatar
            """ + "\n" + ListingSource + "\n" + """
            -- 每筆商品取排序最前的有效照片。沒有照片時仍保留商品，CoverImageId 為 NULL。
            OUTER APPLY (
                SELECT TOP (1) i.UIDIMAGEID FROM dbo.ECSLIMGTBL i
                WHERE i.UIDLISTINGID = l.UIDLISTINGID AND i.VARBIMAGE IS NOT NULL
                ORDER BY i.INTSORTORDER
            ) cover
            WHERE l.TINYSTATUS = @Status
            """;

    public async Task<MarketplacePage> ListPublishedAsync(MarketplaceSearch search, CancellationToken cancellationToken)
    {
        const string conditions = """
             AND l.INTAVAILABLEQTY > 0
             AND (@StoreId IS NULL OR l.UIDSTOREID = @StoreId)
             AND (@CategoryId IS NULL OR (l.UIDCATID = @CategoryId AND EXISTS (
                 SELECT 1 FROM dbo.ECSCATGTBL c WHERE c.UIDCATID = @CategoryId AND c.BITISACTIVE = 1)))
             -- 沒輸入關鍵字時略過此篩選。有輸入時，品名、介紹或賣場名任一欄包含關鍵字即可。
             -- CHARINDEX(關鍵字, 欄位) 回傳從 1 起算的位置，找不到回傳 0，因此用 > 0 判斷是否包含。
             -- COLLATE 指定比較規則。CI 表示不分大小寫，例如搜尋 switch 也能找到 Switch2。
             AND (@Keyword IS NULL
                  OR CHARINDEX(@Keyword, l.NVCHTITLE COLLATE Latin1_General_100_CI_AS_SC) > 0
                  OR CHARINDEX(@Keyword, l.NVCHDESCRIPTION COLLATE Latin1_General_100_CI_AS_SC) > 0
                  OR CHARINDEX(@Keyword, s.NVCHNAME COLLATE Latin1_General_100_CI_AS_SC) > 0)
            """;
        var priceOrder = search.Sort switch
        {
            "low" => "l.DECPRICE ASC, ",
            "high" => "l.DECPRICE DESC, ",
            _ => ""
        };
        // 先用相同條件算總筆數，再排序並取得當頁商品。商品 ID 讓建立時間相同的商品仍有固定順序。
        // OFFSET 跳過前面幾頁的資料，FETCH NEXT 限制這一頁最多取幾筆。
        var sql = $"SELECT COUNT_BIG(*) {ListingSource} WHERE l.TINYSTATUS = @Status {conditions};\n" +
            $"{PublishedProjection} {conditions} ORDER BY {priceOrder}l.DTMCREATEDAT DESC, l.UIDLISTINGID DESC " +
            "OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";
        var parameters = new
        {
            Status = (byte)ListingStatus.Listed, search.StoreId, search.CategoryId, search.Keyword,
            Offset = (search.Page - 1L) * search.PageSize, search.PageSize
        };
        using var results = await unitOfWork.Connection.QueryMultipleAsync(Command(sql, parameters, cancellationToken));
        var total = await results.ReadSingleAsync<long>();
        var items = (await results.ReadAsync<MarketplaceListing>()).AsList();
        return new MarketplacePage(items, total);
    }

    public Task<MarketplaceListing?> FindPublishedAsync(Guid listingId, CancellationToken cancellationToken)
    {
        const string sql = PublishedProjection + " AND l.UIDLISTINGID = @ListingId;";
        var parameters = new { Status = (byte)ListingStatus.Listed, listingId };
        return unitOfWork.Connection.QuerySingleOrDefaultAsync<MarketplaceListing>(Command(sql, parameters, cancellationToken));
    }

    public async Task<ListingForEdit?> FindOwnedAsync(Guid storeId, Guid listingId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT UIDLISTINGID AS ListingId, UIDSTOREID AS StoreId, NVCHTITLE AS Title,
                   NVCHDESCRIPTION AS Description, DECPRICE AS Price, INTAVAILABLEQTY AS AvailableQuantity, TINYSTATUS AS Status,
                   DTMUPDATEDAT AS UpdatedAt, RVROWVERSION AS Version, UIDCATID AS CategoryId
            FROM dbo.ECSLISTBL l
            OUTER APPLY (
                SELECT TOP (1) i.UIDIMAGEID FROM dbo.ECSLIMGTBL i
                WHERE i.UIDLISTINGID = l.UIDLISTINGID AND i.VARBIMAGE IS NOT NULL
                ORDER BY i.INTSORTORDER
            ) cover
            WHERE TINYSTATUS <> 5 AND UIDSTOREID = @StoreId AND UIDLISTINGID = @ListingId;
            """;
        var row = await unitOfWork.Connection.QuerySingleOrDefaultAsync<ListingRow>(
            Command(sql, new { storeId, listingId }, cancellationToken));
        if (row is null)
            return null;

        var listing = Listing.Restore(row.ListingId, row.StoreId, row.CategoryId, row.Title, row.Description,
            new Money(row.Price), (ListingStatus)row.Status, row.UpdatedAt, row.AvailableQuantity);
        return new ListingForEdit(listing, row.Version);
    }

    public Task AddAsync(Listing listing, DateTime utcNow, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.ECSLISTBL (UIDLISTINGID, UIDSTOREID, NVCHTITLE, NVCHDESCRIPTION, DECPRICE,
                                      TINYSTATUS, DTMCREATEDAT, UIDCATID, INTAVAILABLEQTY)
            VALUES (@ListingId, @StoreId, @Title, @Description, @Price, @Status, @CreatedAt, @CategoryId, @AvailableQuantity);
            """;
        var parameters = new
        {
            listing.AvailableQuantity, listing.ListingId, listing.StoreId, listing.CategoryId, listing.Title, listing.Description,
            Price = listing.Price.Amount, Status = (byte)listing.Status, CreatedAt = utcNow
        };
        return unitOfWork.Connection.ExecuteAsync(Command(sql, parameters, cancellationToken));
    }

    public async Task<bool> UpdateAsync(Listing listing, byte[] version, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.ECSLISTBL
            SET INTAVAILABLEQTY = @AvailableQuantity, NVCHTITLE = @Title, NVCHDESCRIPTION = @Description, DECPRICE = @Price,
                TINYSTATUS = @Status, DTMUPDATEDAT = @UpdatedAt, UIDCATID = @CategoryId
            WHERE UIDLISTINGID = @ListingId AND UIDSTOREID = @StoreId AND RVROWVERSION = @Version;
            """;
        var parameters = new
        {
            listing.AvailableQuantity, listing.ListingId, listing.StoreId, listing.CategoryId, listing.Title, listing.Description, listing.UpdatedAt,
            Price = listing.Price.Amount, Status = (byte)listing.Status, version
        };
        return await unitOfWork.Connection.ExecuteAsync(Command(sql, parameters, cancellationToken)) == 1;
    }

    private CommandDefinition Command(string sql, object parameters, CancellationToken cancellationToken) =>
        new(sql, parameters, transaction: unitOfWork.Transaction, cancellationToken: cancellationToken);

    private sealed record ListingRow(Guid ListingId, Guid StoreId, string Title, string? Description,
        decimal Price, int AvailableQuantity, byte Status, DateTime? UpdatedAt, byte[] Version, Guid? CategoryId);
}







