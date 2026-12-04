using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSystem.Web.Areas.Frontend.Controllers;

[Area("Frontend")]
[Authorize]
public sealed class CommerceController : Controller
{
    [HttpGet("/Cart")]
    public IActionResult Cart() => View();

    [HttpGet("/Orders/Buying")]
    public IActionResult Buying() => View("Orders", true);

    [HttpGet("/Orders/Selling")]
    public IActionResult Selling() => View("Orders", false);

    [HttpGet("/Orders/{id:guid}")]
    public IActionResult Details(Guid id) => View(id);
}

