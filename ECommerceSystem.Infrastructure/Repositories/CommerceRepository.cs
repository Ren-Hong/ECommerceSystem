using ECommerceSystem.Application.Dtos;
using Dapper;
using ECommerceSystem.Application.Abstractions.Persistence;
using ECommerceSystem.Application.Abstractions.Repositories;
using ECommerceSystem.Domain.Orders;

namespace ECommerceSystem.Infrastructure.Repositories;

public sealed class CommerceRepository(IUnitOfWork work) : ICommerceRepository
{
    public async Task<IReadOnlyList<CartItem>> CartAsync(Guid buyer, CancellationToken ct, bool lockItems = false) =>
        (await work.Connection.QueryAsync<CartItem>(Command($"""
            SELECT l.UIDLISTINGID AS ListingId, s.UIDOWNERACCTID AS SellerId, s.NVCHNAME AS StoreName,
                   l.NVCHTITLE AS Title, l.DECPRICE AS Price, l.TINYSTATUS AS Status, l.RVROWVERSION AS Version,
                   c.INTQUANTITY AS Quantity, l.INTAVAILABLEQTY AS AvailableQuantity, cover.UIDIMAGEID AS CoverImageId,
                   s.UIDSTOREID AS StoreId, CAST(CASE WHEN s.VARBAVATAR IS NULL THEN 0 ELSE 1 END AS bit) AS StoreHasAvatar
            FROM dbo.ECSCARTITMTBL c {(lockItems ? "WITH (UPDLOCK, HOLDLOCK)" : "")}
            JOIN dbo.ECSLISTBL l ON l.UIDLISTINGID = c.UIDLISTINGID
            JOIN dbo.ECSSTORTBL s ON s.UIDSTOREID = l.UIDSTOREID
            OUTER APPLY (
                SELECT TOP (1) i.UIDIMAGEID FROM dbo.ECSLIMGTBL i
                WHERE i.UIDLISTINGID = l.UIDLISTINGID AND l.TINYSTATUS = 1 AND i.VARBIMAGE IS NOT NULL
                ORDER BY i.INTSORTORDER
            ) cover
            WHERE c.UIDBUYERACCTID = @Buyer ORDER BY c.DTMADDEDAT DESC, l.UIDLISTINGID;
            """, new { buyer }, ct))).AsList();

    public async Task<bool> AddToCartAsync(Guid buyer, Guid listingId, int? quantity, CancellationToken ct) =>
        await work.Connection.ExecuteScalarAsync<bool>(Command("""
            IF NOT EXISTS (
                SELECT 1 FROM dbo.ECSLISTBL l JOIN dbo.ECSSTORTBL s ON s.UIDSTOREID = l.UIDSTOREID
                WHERE l.UIDLISTINGID = @ListingId AND l.TINYSTATUS = 1 AND l.INTAVAILABLEQTY >= COALESCE(@Quantity, 1) AND s.UIDOWNERACCTID <> @Buyer
            )
            BEGIN
                SELECT CAST(0 AS bit);
                RETURN;
            END;
            UPDATE dbo.ECSCARTITMTBL WITH (UPDLOCK, SERIALIZABLE)
            SET INTQUANTITY = COALESCE(@Quantity, INTQUANTITY)
            WHERE UIDBUYERACCTID = @Buyer AND UIDLISTINGID = @ListingId;
            IF @@ROWCOUNT = 0
                INSERT dbo.ECSCARTITMTBL (UIDBUYERACCTID, UIDLISTINGID, INTQUANTITY)
                VALUES (@Buyer, @ListingId, COALESCE(@Quantity, 1));
            SELECT CAST(1 AS bit);
            """, new { buyer, listingId, quantity }, ct));

    public Task RemoveFromCartAsync(Guid buyer, Guid[] listingIds, CancellationToken ct) =>
        work.Connection.ExecuteAsync(Command("""
            DELETE FROM dbo.ECSCARTITMTBL WHERE UIDBUYERACCTID = @Buyer AND UIDLISTINGID IN @ListingIds;
            """, new { buyer, listingIds }, ct));

    public async Task<bool> ReserveAsync(Guid listingId, byte[] version, int quantity, CancellationToken ct) =>
        await work.Connection.ExecuteAsync(Command("""
            UPDATE dbo.ECSLISTBL SET INTAVAILABLEQTY = INTAVAILABLEQTY - @Quantity, DTMUPDATEDAT = SYSUTCDATETIME()
            WHERE UIDLISTINGID = @ListingId AND TINYSTATUS = 1 AND RVROWVERSION = @Version
              AND INTAVAILABLEQTY >= @Quantity;
            """, new { listingId, version, quantity }, ct)) == 1;

    public async Task InsertOrderAsync(Order order, IReadOnlyList<PurchasedItem> items, DateTime now, CancellationToken ct)
    {
        await work.Connection.ExecuteAsync(Command("""
            INSERT dbo.ECSORDTBL (UIDORDERID, VCHORDERNO, UIDBUYERACCTID, UIDSELLERACCTID, DECTOTALAMOUNT, DTMCREATEDAT)
            VALUES (@Id, @Number, @BuyerId, @SellerId, @Total, @Now);
            """, new { order.Id, Number = order.Id.ToString("N").ToUpperInvariant(), order.BuyerId, order.SellerId,
                Total = Order.TotalFor(items).Amount, now }, ct));

        const string insert = """
            INSERT dbo.ECSORDITMTBL (UIDORDERID, UIDLISTINGID, NVCHTITLESNAPSHOT, DECUNITPRICE, INTQUANTITY)
            VALUES (@Id, @ListingId, @Title, @Price, @Quantity);
            """;
        var parameters = items.Select(item => new { order.Id, item.ListingId, item.Title, item.Quantity, Price = item.Price.Amount });
        await work.Connection.ExecuteAsync(Command(insert, parameters, ct));
    }

    public async Task<Order?> LockOrderAsync(Guid orderId, Guid actor, CancellationToken ct)
    {
        var row = await work.Connection.QuerySingleOrDefaultAsync<OrderState>(Command("""
            SELECT UIDORDERID AS Id, UIDBUYERACCTID AS BuyerId, UIDSELLERACCTID AS SellerId, TINYSTATUS AS Status
            FROM dbo.ECSORDTBL WITH (UPDLOCK, HOLDLOCK) WHERE UIDORDERID = @OrderId;
            """, new { orderId }, ct));
        if (row is null || (row.BuyerId != actor && row.SellerId != actor))
            return null;

        return Order.Restore(row.Id, row.BuyerId, row.SellerId, (OrderStatus)row.Status);
    }

    public async Task UpdateOrderAsync(Order order, DateTime now, CancellationToken ct)
    {
        if (order.Status == OrderStatus.Cancelled)
        {
            await work.Connection.ExecuteAsync(Command("""
                UPDATE l SET INTAVAILABLEQTY = l.INTAVAILABLEQTY + i.INTQUANTITY, DTMUPDATEDAT = @Now
                FROM dbo.ECSLISTBL l JOIN dbo.ECSORDITMTBL i ON i.UIDLISTINGID = l.UIDLISTINGID
                WHERE i.UIDORDERID = @Id AND i.DTMRELEASEDAT IS NULL;

                UPDATE dbo.ECSORDITMTBL SET DTMRELEASEDAT = @Now
                WHERE UIDORDERID = @Id AND DTMRELEASEDAT IS NULL;
                """, new { order.Id, now }, ct));
        }
        await work.Connection.ExecuteAsync(Command("""
            UPDATE dbo.ECSORDTBL
            SET TINYSTATUS = @Status,
                DTMPAIDAT = CASE WHEN @Status = 2 THEN @Now ELSE DTMPAIDAT END,
                DTMSHIPPEDAT = CASE WHEN @Status = 3 THEN @Now ELSE DTMSHIPPEDAT END,
                DTMCOMPLETEDAT = CASE WHEN @Status = 4 THEN @Now ELSE DTMCOMPLETEDAT END,
                DTMCANCELLEDAT = CASE WHEN @Status = 5 THEN @Now ELSE DTMCANCELLEDAT END
            WHERE UIDORDERID = @Id;
            """, new { order.Id, Status = (byte)order.Status, now }, ct));
    }

    public Task<CommerceOverview> OverviewAsync(CancellationToken ct) =>
        work.Connection.QuerySingleAsync<CommerceOverview>(Command("""
            SELECT (SELECT COUNT_BIG(*) FROM dbo.ECSACCTBL) AS Accounts,
                   (SELECT COUNT_BIG(*) FROM dbo.ECSSTORTBL) AS Stores,
                   (SELECT COUNT_BIG(*) FROM dbo.ECSLISTBL WHERE TINYSTATUS = 1 AND INTAVAILABLEQTY > 0) AS Listed,
                   (SELECT COUNT_BIG(*) FROM dbo.ECSORDTBL WHERE TINYSTATUS = 1) AS PendingPayment,
                   (SELECT COUNT_BIG(*) FROM dbo.ECSORDTBL WHERE TINYSTATUS = 2) AS AwaitingShipment,
                   (SELECT COUNT_BIG(*) FROM dbo.ECSORDTBL WHERE TINYSTATUS = 4) AS Completed;
            """, new { }, ct));

    private const string OrderProjection = """
        SELECT o.UIDORDERID AS OrderId, o.VCHORDERNO AS OrderNo,
               COALESCE(NULLIF(a.NVCHDISPLAYNAME, N''), a.NVCHUSERNAME COLLATE DATABASE_DEFAULT) AS Counterparty,
               o.DECTOTALAMOUNT AS Total, o.TINYSTATUS AS Status, o.DTMCREATEDAT AS CreatedAt,
               o.DTMPAIDAT AS PaidAt, o.DTMSHIPPEDAT AS ShippedAt,
               o.DTMCOMPLETEDAT AS CompletedAt, o.DTMCANCELLEDAT AS CancelledAt
        FROM dbo.ECSORDTBL o
        JOIN dbo.ECSACCTBL a ON a.UIDACCTID = CASE WHEN o.UIDBUYERACCTID = @Actor
            THEN o.UIDSELLERACCTID ELSE o.UIDBUYERACCTID END
        """;

    public async Task<IReadOnlyList<OrderSummary>> ListOrdersAsync(Guid actor, bool buying, CancellationToken ct)
    {
        var predicate = buying ? "o.UIDBUYERACCTID = @Actor" : "o.UIDSELLERACCTID = @Actor";
        return (await work.Connection.QueryAsync<OrderSummary>(Command(
            $"{OrderProjection} WHERE {predicate} ORDER BY o.DTMCREATEDAT DESC, o.UIDORDERID DESC;",
            new { actor }, ct))).AsList();
    }

    public async Task<OrderDetails?> DetailsAsync(Guid actor, Guid id, CancellationToken ct)
    {
        var order = await work.Connection.QuerySingleOrDefaultAsync<OrderSummary>(Command(OrderProjection + """
             WHERE o.UIDORDERID = @Id AND @Actor IN (o.UIDBUYERACCTID, o.UIDSELLERACCTID);
            """, new { actor, id }, ct));
        if (order is null) return null;

        var isBuyer = await work.Connection.ExecuteScalarAsync<bool>(Command("""
            SELECT CAST(CASE WHEN UIDBUYERACCTID = @Actor THEN 1 ELSE 0 END AS bit)
            FROM dbo.ECSORDTBL WHERE UIDORDERID = @Id;
            """, new { actor, id }, ct));
        var lines = await OrderLinesAsync(id, ct);
        return new OrderDetails(order, isBuyer, lines);
    }

    public async Task<PartnerOrder?> PartnerOrderAsync(Guid id, CancellationToken ct)
    {
        var order = await work.Connection.QuerySingleOrDefaultAsync<PartnerOrderHeader>(Command("""
            SELECT UIDORDERID AS OrderId, VCHORDERNO AS OrderNo, DECTOTALAMOUNT AS Total,
                   TINYSTATUS AS Status, DTMCREATEDAT AS CreatedAt
            FROM dbo.ECSORDTBL
            WHERE UIDORDERID = @Id;
            """, new { id }, ct));
        if (order is null) return null;

        var lines = await OrderLinesAsync(id, ct);
        return new PartnerOrder(order.OrderId, order.OrderNo, order.Total, order.Status, order.CreatedAt, lines);
    }

    private async Task<IReadOnlyList<OrderLine>> OrderLinesAsync(Guid id, CancellationToken ct) =>
        (await work.Connection.QueryAsync<OrderLine>(Command("""
            SELECT UIDLISTINGID AS ListingId, NVCHTITLESNAPSHOT AS Title, DECUNITPRICE AS Price, INTQUANTITY AS Quantity
            FROM dbo.ECSORDITMTBL WHERE UIDORDERID = @Id ORDER BY UIDLISTINGID;
            """, new { id }, ct))).AsList();

    private CommandDefinition Command(string sql, object parameters, CancellationToken ct) =>
        new(sql, parameters, transaction: work.Transaction, cancellationToken: ct);

    private sealed record OrderState(Guid Id, Guid BuyerId, Guid SellerId, byte Status);
    private sealed record PartnerOrderHeader(Guid OrderId, string OrderNo, decimal Total, byte Status, DateTime CreatedAt);
}




