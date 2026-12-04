using ECommerceSystem.Domain.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSystem.Web.Areas.Backend.Controllers;

[Area("Backend")]
[Authorize(Roles = Account.AdministratorLevel)]
[Route("Backend/Categories")]
public sealed class CategoriesController : Controller
{
    [HttpGet]
    public IActionResult Index() => View();
}
