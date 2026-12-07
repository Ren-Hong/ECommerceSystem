using ECommerceSystem.Application.Dtos;
using ECommerceSystem.Web.Security;
using System.Security.Claims;
using ECommerceSystem.Application.Abstractions.Repositories;
using ECommerceSystem.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceSystem.Web.Areas.Frontend.Controllers;

[Area("Frontend")]
[ApiController]
[Authorize]
[Route("api/listing-images")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class ListingImagesApiController(ListingImageService images) : ControllerBase
{
    private const long MaxRequestBytes = 20L * 1024 * 1024 + 65536;
    private Guid Actor => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("listing/{listingId:guid}")]
    public async Task<IActionResult> List(Guid listingId, CancellationToken ct)
    {
        var result = await images.ListAsync(listingId, Actor, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("{imageId:guid}")]
    public async Task<IActionResult> Read(Guid imageId, CancellationToken ct)
    {
        var image = await images.ReadAsync(imageId, Actor, ct);
        if (image is null) return NotFound();

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(image.Content, image.MediaType);
    }

    [HttpPost("listing/{listingId:guid}")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<IActionResult> Upload(Guid listingId, [FromForm] List<IFormFile> files, CancellationToken ct)
    {
        if (files.Count == 0)
            return BadRequest(new { message = "請至少選擇一張圖片。" });

        var uploads = new List<ListingImageUpload>(files.Count);
        foreach (var file in files)
        {
            if (file.Length is < 1 or > ListingImageService.MaxImageBytes)
                return BadRequest(new { message = "每張圖片限 4 MB。" });

            using var buffer = new MemoryStream((int)file.Length);
            await file.CopyToAsync(buffer, ct);
            var bytes = buffer.ToArray();
            var mediaType = ImageUploadFormat.Detect(bytes);
            if (mediaType is null)
                return BadRequest(new { message = "僅支援 JPEG、PNG、WebP 圖片。" });

            uploads.Add(new ListingImageUpload(mediaType, bytes));
        }

        return await images.AddAsync(listingId, Actor, uploads, ct)
            ? Ok(new { message = "圖片已上傳。" })
            : Conflict(new { message = "無法新增圖片。請確認這是你的商品，且仍可編輯。" });
    }

    [HttpDelete("listing/{listingId:guid}/{imageId:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid listingId, Guid imageId, CancellationToken ct) =>
        await images.RemoveAsync(listingId, imageId, Actor, ct) ? NoContent() : NotFound();

    [HttpPut("listing/{listingId:guid}/order")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reorder(Guid listingId, PhotoOrder request, CancellationToken ct) =>
        await images.ReorderAsync(listingId, Actor, request.OriginalOrder, request.ImageIds, ct)
            ? NoContent()
            : Conflict(new { message = "無法儲存排序。請重新開啟照片管理，確認商品仍可編輯後再試。" });

    public sealed record PhotoOrder(Guid[] OriginalOrder, Guid[] ImageIds);
}

