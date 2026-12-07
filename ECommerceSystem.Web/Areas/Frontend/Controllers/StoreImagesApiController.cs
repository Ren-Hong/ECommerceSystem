using ECommerceSystem.Application.Dtos;
using System.Security.Claims;
using ECommerceSystem.Application.Abstractions.Repositories;
using ECommerceSystem.Application.Services;
using ECommerceSystem.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSystem.Web.Areas.Frontend.Controllers;

[Area("Frontend")]
[ApiController]
[Authorize]
[Route("api/store-images/{storeId:guid}")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class StoreImagesApiController(MyStoreService stores) : ControllerBase
{
    private const long MaxRequestBytes = ImageUploadFormat.MaxImageBytes + 65536L;

    [HttpGet]
    public async Task<IActionResult> Availability(Guid storeId, CancellationToken ct)
    {
        var availability = await stores.FindImagesAsync(storeId, ct);
        return availability is null ? NotFound() : Ok(availability);
    }

    [HttpGet("{kind}")]
    public async Task<IActionResult> Read(Guid storeId, string kind, CancellationToken ct)
    {
        if (Slot(kind) is not StoreImageSlot slot) return NotFound();

        var image = await stores.ReadImageAsync(storeId, slot, ct);
        if (image is null) return NotFound();

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(image.Content, image.MediaType);
    }

    [HttpPut("{kind}")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<IActionResult> Upload(Guid storeId, string kind, IFormFile file, CancellationToken ct)
    {
        if (Slot(kind) is not StoreImageSlot slot) return NotFound();
        if (!TryGetActor(out var owner)) return Unauthorized();
        if (file.Length is < 1 or > ImageUploadFormat.MaxImageBytes)
            return BadRequest(new { message = "每張圖片限 4 MB。" });

        using var buffer = new MemoryStream((int)file.Length);
        await file.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();
        var format = ImageUploadFormat.Detect(bytes);
        if (format is null)
            return BadRequest(new { message = "僅支援 JPEG、PNG 或 WebP 圖片。" });

        return await stores.SaveImageAsync(storeId, owner, slot, new StoreImage(format, bytes), ct)
            ? NoContent()
            : NotFound();
    }

    [HttpDelete("{kind}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(Guid storeId, string kind, CancellationToken ct)
    {
        if (Slot(kind) is not StoreImageSlot slot) return NotFound();
        if (!TryGetActor(out var owner)) return Unauthorized();

        return await stores.SaveImageAsync(storeId, owner, slot, null, ct) ? NoContent() : NotFound();
    }

    private bool TryGetActor(out Guid actor) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out actor) && actor != Guid.Empty;

    private static StoreImageSlot? Slot(string kind) => kind switch
    {
        "avatar" => StoreImageSlot.Avatar,
        "cover" => StoreImageSlot.Cover,
        _ => null
    };
}
