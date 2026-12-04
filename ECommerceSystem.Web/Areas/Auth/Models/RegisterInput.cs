using System.ComponentModel.DataAnnotations;

namespace ECommerceSystem.Web.Areas.Auth.Models;

public sealed class RegisterInput
{
    [Required(ErrorMessage = "請輸入帳號。")]
    [StringLength(50, ErrorMessage = "帳號最多 50 個字元。")]
    [Display(Name = "帳號")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "請輸入顯示名稱。")]
    [StringLength(100, ErrorMessage = "顯示名稱最多 100 個字元。")]
    [Display(Name = "顯示名稱")]
    public string DisplayName { get; set; } = string.Empty;

    [Required(ErrorMessage = "請輸入密碼。")]
    [StringLength(72, MinimumLength = 8, ErrorMessage = "密碼需為 8 至 72 個字元。")]
    [DataType(DataType.Password)]
    [Display(Name = "密碼")]
    public string Password { get; set; } = string.Empty;
}
