using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSystem.Web.Areas.Frontend.Controllers;

[Area("Frontend")]
[Authorize]
public sealed class StorefrontController : Controller
{
    [HttpGet("/Stores/{id:guid}")]
    public IActionResult Index(Guid id)
    {
        ViewData["StoreId"] = id;
        return View("~/Views/Home/Index.cshtml");
    }
}

