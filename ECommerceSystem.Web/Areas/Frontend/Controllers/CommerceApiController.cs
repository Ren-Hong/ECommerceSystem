using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using ECommerceSystem.Application.Services;
using ECommerceSystem.Domain.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ECommerceSystem.Web.Areas.Frontend.Controllers;

[Area("Frontend")]
[ApiController]
[Authorize]
[Route("api/commerce")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class CommerceApiController(CommerceService commerce) : ControllerBase
{
    private Guid Actor => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("cart")]
    public async Task<IActionResult> Cart(CancellationToken ct) => Ok((await commerce.CartAsync(Actor, ct))
        .Select(item => new { item.ListingId, item.SellerId, item.StoreName, item.Title, item.Price, item.Status,
            item.Version, item.Quantity, item.AvailableQuantity, item.CoverImageId, item.StoreId, item.StoreHasAvatar }));

    [HttpPut("cart/{listing:guid}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Add(Guid listing,
        [Range(1, ECommerceSystem.Domain.Listings.Listing.MaxQuantity)] int? quantity, CancellationToken ct) => Mutate(async () =>
        await commerce.AddAsync(Actor, listing, quantity, ct)
            ? NoContent()
            : Conflict(new { message = "商品無法加入購物車，可能庫存不足、已下架，或屬於你的賣場。" }));

    [HttpDelete("cart/{listing:guid}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Remove(Guid listing, CancellationToken ct) => Mutate(async () =>
    {
        await commerce.RemoveAsync(Actor, listing, ct);
        return NoContent();
    });

    [HttpPost("orders")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Checkout(CheckoutInput input, CancellationToken ct) => Mutate(async () =>
    {
        if (input.OrderId == Guid.Empty || input.Selections.Any(pair => pair.Key == Guid.Empty || pair.Value is not { Length: 8 }) ||
            input.Selections.Count is < 1 or > 50 ||
            (input.Quantities is not null && input.Quantities.Count != input.Selections.Count))
            return BadRequest(new { message = "請確認結帳商品。" });

        var orderId = await commerce.CheckoutAsync(Actor, input.OrderId, input.Selections, input.Quantities, ct);
        return CreatedAtAction(nameof(Details), new { id = orderId }, new { orderId });
    });

    [HttpGet("orders")]
    public async Task<IActionResult> Orders(bool buying, CancellationToken ct) =>
        Ok(await commerce.OrdersAsync(Actor, buying, ct));

    [HttpGet("orders/{id:guid}")]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        var order = await commerce.DetailsAsync(Actor, id, ct);
        return order is null ? NotFound() : Ok(order);
    }

    [HttpPost("orders/{id:guid}/{actionName}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Advance(Guid id, string actionName, CancellationToken ct) => Mutate(async () =>
    {
        OrderAction? action = actionName switch
        {
            "pay" => OrderAction.Pay,
            "ship" => OrderAction.Ship,
            "complete" => OrderAction.Complete,
            "cancel" => OrderAction.Cancel,
            _ => null
        };
        if (action is null) return NotFound();

        return await commerce.AdvanceAsync(Actor, id, action.Value, ct) ? NoContent() : NotFound();
    });

    private async Task<IActionResult> Mutate(Func<Task<IActionResult>> action)
    {
        try
        {
            return await action();
        }
        catch (OrderRuleException exception)
        {
            return Conflict(new { message = exception.Message });
        }
        catch (ArgumentOutOfRangeException)
        {
            return BadRequest(new { message = "訂單總金額超出可處理範圍。" });
        }
        catch (SqlException exception) when (exception.Number is 1205 or 2601 or 2627)
        {
            return Conflict(new { message = "商品或訂單剛有變動，請重新確認後再試。" });
        }
    }

    public sealed class CheckoutInput
    {
        public Guid OrderId { get; set; }

        [Required]
        public Dictionary<Guid, byte[]> Selections { get; set; } = [];
        public Dictionary<Guid, int>? Quantities { get; set; }
    }
}


