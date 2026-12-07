using ECommerceSystem.Application.Dtos;
using System.ComponentModel.DataAnnotations;
using ECommerceSystem.Application.Abstractions.Repositories;
using System.Globalization;
using System.Security.Claims;
using ECommerceSystem.Application.Services;
using ECommerceSystem.Web.Areas.Frontend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSystem.Web.Areas.Frontend.Controllers;

[Area("Frontend")]
[ApiController]
[Authorize]
[Route("api/listings")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class ListingsApiController(ListingService listings) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Browse(Guid? storeId, Guid? categoryId, CancellationToken cancellationToken,
        [StringLength(100)] string? q = null, string sort = "recent", [Range(1, int.MaxValue)] int page = 1,
        [Range(1, 100)] int pageSize = 24)
    {
        if (sort is not ("recent" or "low" or "high"))
            return BadRequest(new { message = "商品排序選項不正確。" });

        var keyword = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        var result = await listings.ListPublishedAsync(new MarketplaceSearch(storeId, categoryId, keyword, sort, page, pageSize), cancellationToken);
        return Ok(new { items = result.Items.Select(ToMarketplaceResponse), result.Total, page, pageSize });
    }

    [HttpGet("{listingId:guid}")]
    public async Task<IActionResult> Details(Guid listingId, CancellationToken cancellationToken)
    {
        var item = await listings.FindPublishedAsync(listingId, cancellationToken);
        return item is null ? NotFound(new { message = "商品目前無法購買。" }) : Ok(ToMarketplaceResponse(item));
    }

    private object ToMarketplaceResponse(MarketplaceListing item) => new
    {
        item.ListingId, item.StoreId, item.StoreName, item.Title, item.Description, item.CoverImageId, item.CategoryId, item.StoreHasAvatar,
        IsOwner = TryGetAccountId(out var accountId) && item.SellerId == accountId,
        item.AvailableQuantity,
        Price = item.Price.ToString("0.00", CultureInfo.InvariantCulture)
    };

    [HttpGet("store/{storeId:guid}")]
    public async Task<IActionResult> Storefront(Guid storeId, CancellationToken cancellationToken)
    {
        var store = await listings.StorefrontAsync(storeId, cancellationToken);
        return store is null ? NotFound(new { message = "找不到這個賣場。" }) : Ok(store);
    }

    [HttpGet("mine")]
    public async Task<IActionResult> Mine(CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var result = await listings.ListOwnedAsync(accountId, cancellationToken);
        return Ok(new
        {
            result.HasStore,
            Items = result.Items.Select(item => new
            {
                item.ListingId, item.Title, item.Description, item.Status, item.Version, item.CoverImageId, item.CategoryId, item.ImageCount,
                PreviewImageIds = item.PreviewImageKeys?.Split(',') ?? [],
                item.AvailableQuantity,
                Price = item.Price.ToString("0.00", CultureInfo.InvariantCulture)
            })
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Publish(ListingInput input, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();
        if (input.AvailableQuantity == 0)
            return BadRequest(new { message = "新刊登的庫存至少需要 1 件。" });

        try
        {
            var result = await listings.PublishAsync(accountId, input.CategoryId!.Value, input.Title, input.Description, input.Price!.Value, input.AvailableQuantity!.Value, cancellationToken);
            return result == ListingResult.Saved
                ? StatusCode(StatusCodes.Status201Created, new { message = "商品已上架。" })
                : result == ListingResult.InvalidCategory
                    ? BadRequest(new { message = "請選擇啟用中的分類。" })
                    : Conflict(new { message = "請先建立賣場。" });
        }
        catch (ArgumentException exception)
        {
            return ValidationError(exception);
        }
    }

    [HttpPut("{listingId:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid listingId, ListingEditInput input, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        try
        {
            var result = await listings.EditAsync(accountId, listingId, input.Version, input.CategoryId!.Value, input.Title,
                input.Description, input.Price!.Value, input.AvailableQuantity!.Value, cancellationToken);
            return ChangeResult(result, "商品資料已儲存。");
        }
        catch (ArgumentException exception)
        {
            return ValidationError(exception);
        }
    }

    [HttpPost("{listingId:guid}/delist")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delist(Guid listingId, ListingVersionInput input, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var result = await listings.DelistAsync(accountId, listingId, input.Version, cancellationToken);
        return ChangeResult(result, "商品已下架。");
    }

    [HttpPost("{listingId:guid}/relist")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Relist(Guid listingId, ListingVersionInput input, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var result = await listings.RelistAsync(accountId, listingId, input.Version, cancellationToken);
        return result == ListingResult.InvalidCategory
            ? BadRequest(new { message = "請先編輯商品並選擇啟用中的分類，再重新上架。" })
            : ChangeResult(result, "商品已重新上架。");
    }

    [HttpDelete("{listingId:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid listingId, ListingVersionInput input, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var result = await listings.DeleteAsync(accountId, listingId, input.Version, cancellationToken);
        return ChangeResult(result, "商品已刪除。");
    }

    private IActionResult ChangeResult(ListingResult result, string message) => result switch
    {
        ListingResult.Saved => Ok(new { message }),
        ListingResult.InvalidCategory => BadRequest(new { message = "請選擇啟用中的分類。" }),
        ListingResult.NotFound => NotFound(new { message = "找不到這件商品。" }),
        _ => Conflict(new { message = "商品狀態或資料已變更，請重新載入後再操作。" })
    };

    private IActionResult ValidationError(ArgumentException exception) =>
        BadRequest(new { message = exception.Message.Split(Environment.NewLine)[0] });

    private bool TryGetAccountId(out Guid accountId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out accountId) && accountId != Guid.Empty;
}






