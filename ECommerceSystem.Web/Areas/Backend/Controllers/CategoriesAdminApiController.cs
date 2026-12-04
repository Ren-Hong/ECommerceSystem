using ECommerceSystem.Application.Services;
using ECommerceSystem.Domain.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSystem.Web.Areas.Backend.Controllers;

[Area("Backend")]
[Authorize(Roles = Account.AdministratorLevel)]
[ApiController]
[Route("api/admin/categories")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class CategoriesAdminApiController(CategoryService categories) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) => Ok(await categories.ListAsync(false, ct));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Create(CategoryInput input, CancellationToken ct) => Save(null, input, ct);

    [HttpPut("{id:guid}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Edit(Guid id, CategoryInput input, CancellationToken ct) => Save(id, input, ct);

    private async Task<IActionResult> Save(Guid? id, CategoryInput input, CancellationToken ct)
    {
        try
        {
            return await categories.SaveAsync(id, input.Name, input.SortOrder, input.IsActive, input.Icon, ct)
                ? Ok(new { message = "分類已儲存。" })
                : Conflict(new { message = "分類名稱已使用，或找不到要編輯的分類。" });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    public sealed record CategoryInput(string Name, int SortOrder, bool IsActive, byte Icon);
}

