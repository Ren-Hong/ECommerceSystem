using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSystem.Web.Areas.Frontend.Controllers;

[Area("Frontend")]
[Authorize]
[Route("MyStore")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class MyStoreController : Controller
{
    [HttpGet]
    public IActionResult Index() => View();
}
