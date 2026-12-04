using System.ComponentModel.DataAnnotations;
using ECommerceSystem.Domain.Stores;

namespace ECommerceSystem.Web.Areas.Frontend.Models;

public sealed class StoreInput
{
    [Required(ErrorMessage = "請輸入賣場名稱。")]
    [StringLength(Store.MaxNameLength, ErrorMessage = "賣場名稱最多 {1} 個字元。")]
    [Display(Name = "賣場名稱")]
    public string Name { get; set; } = string.Empty;

    [StringLength(Store.MaxDescriptionLength, ErrorMessage = "賣場介紹最多 {1} 個字元。")]
    [Display(Name = "賣場介紹")]
    public string? Description { get; set; }
}
