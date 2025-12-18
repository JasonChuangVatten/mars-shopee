using System.ComponentModel.DataAnnotations;

namespace MarsShopee.Web.Models.Auth;

public class LoginRequest
{
    [Required(ErrorMessage = "請輸入帳號")]
    [StringLength(50, ErrorMessage = "帳號長度不可超過 50 字元")]
    public string Username { get; set; } = null!;

    [Required(ErrorMessage = "請輸入密碼")]
    public string Password { get; set; } = null!;

    [Required(ErrorMessage = "請輸入驗證碼")]
    [StringLength(6, MinimumLength = 6, ErrorMessage = "驗證碼必須為 6 位數字")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "驗證碼必須為 6 位數字")]
    public string CaptchaCode { get; set; } = null!;
}
