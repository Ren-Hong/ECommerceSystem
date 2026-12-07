using ECommerceSystem.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSystem.Web.Controllers;

[ApiController]
[Authorize(Policy = "OrdersRead")]
[Route("api/partner/orders")]
public sealed class PartnerOrdersController(CommerceService commerce) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Details(Guid id, CancellationToken ct)
    {
        // OrdersRead Policy 已檢查 Token。通過後就能依訂單 ID 查詢各商家的訂單。
        var order = await commerce.PartnerOrderAsync(id, ct);
        return order is null ? NotFound() : Ok(order);
    }
}
