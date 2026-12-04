using System.Security.Claims;
using ECommerceSystem.Application.Services;
using ECommerceSystem.Web.Areas.Frontend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSystem.Web.Areas.Frontend.Controllers;

[Area("Frontend")]
[ApiController]
[Authorize]
[Route("api/my-store")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class MyStoreApiController(MyStoreService stores) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<MyStoreDetails>> Get(CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var store = await stores.FindAsync(accountId, cancellationToken);
        return store is null ? NotFound() : Ok(store);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StoreInput input, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var created = await stores.CreateAsync(accountId, input.Name, input.Description, cancellationToken);
        return created
            ? CreatedAtAction(nameof(Get), new { message = "賣場已建立。" })
            : Conflict(new { message = "你已經有一個賣場，請重新整理頁面後編輯。" });
    }

    [HttpPut]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(StoreInput input, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized();

        var updated = await stores.EditAsync(accountId, input.Name, input.Description, cancellationToken);
        return updated
            ? Ok(new { message = "賣場資料已儲存。" })
            : NotFound(new { message = "尚未建立賣場，請重新整理頁面後建立。" });
    }

    private bool TryGetAccountId(out Guid accountId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out accountId) && accountId != Guid.Empty;
}
