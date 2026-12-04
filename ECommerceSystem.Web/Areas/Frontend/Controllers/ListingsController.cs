using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSystem.Web.Areas.Frontend.Controllers;

[Area("Frontend")]
[Authorize]
[Route("MyStore/Listings")]
public sealed class ListingsController : Controller
{
    [HttpGet]
    public IActionResult Index() => View();

    [HttpGet("/Products/{id:guid}")]
    public IActionResult Details(Guid id) => View(id);
}

