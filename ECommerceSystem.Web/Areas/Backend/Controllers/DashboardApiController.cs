using ECommerceSystem.Application.Services;
using ECommerceSystem.Domain.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSystem.Web.Areas.Backend.Controllers;

[Area("Backend")]
[Authorize(Roles = Account.AdministratorLevel)]
[ApiController]
[Route("api/admin/dashboard")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class DashboardApiController(CommerceService commerce) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) => Ok(await commerce.OverviewAsync(ct));
}

