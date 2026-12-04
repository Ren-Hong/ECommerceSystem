using ECommerceSystem.Domain.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSystem.Web.Areas.Backend.Controllers;

[Area("Backend")]
[Authorize(Roles = Account.AdministratorLevel)]
public sealed class DashboardController : Controller
{
    [HttpGet("/Backend")]
    public IActionResult Index() => View();
}
