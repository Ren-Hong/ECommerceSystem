using System.ComponentModel.DataAnnotations;
using ECommerceSystem.Domain.Listings;

namespace ECommerceSystem.Web.Areas.Frontend.Models;

public class ListingInput
{
    [Required(ErrorMessage = "請輸入商品名稱。")]
    [StringLength(Listing.MaxTitleLength, ErrorMessage = "商品名稱最多 {1} 個字元。")]
    public string Title { get; set; } = string.Empty;

    [StringLength(Listing.MaxDescriptionLength, ErrorMessage = "商品介紹最多 {1} 個字元。")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "請輸入商品價格。")]
    public decimal? Price { get; set; }

    [Required(ErrorMessage = "請輸入庫存數量。")]
    [Range(0, Listing.MaxQuantity, ErrorMessage = "庫存需介於 0 與 {2} 件。")]
    public int? AvailableQuantity { get; set; }

    [Required(ErrorMessage = "請選擇商品分類。")]
    public Guid? CategoryId { get; set; }
}

public sealed class ListingEditInput : ListingInput
{
    [Required, MinLength(8), MaxLength(8)]
    public byte[] Version { get; set; } = [];
}

public sealed class ListingVersionInput
{
    [Required, MinLength(8), MaxLength(8)]
    public byte[] Version { get; set; } = [];
}


