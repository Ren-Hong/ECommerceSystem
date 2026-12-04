using ECommerceSystem.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSystem.Web.Areas.Frontend.Controllers;

[Area("Frontend")]
[ApiController]
[Authorize]
[Route("api/categories")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class CategoriesApiController(CategoryService categories) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) => Ok(await categories.ListAsync(true, ct));
}
