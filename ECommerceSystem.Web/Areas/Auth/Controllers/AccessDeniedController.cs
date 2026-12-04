using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSystem.Web.Areas.Auth.Controllers;

[Area("Auth")]
[Authorize]
public sealed class AccessDeniedController : Controller
{
    [HttpGet("/AccessDenied")]
    public IActionResult Index()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }
}
