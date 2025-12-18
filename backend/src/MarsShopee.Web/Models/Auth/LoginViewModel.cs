using System.ComponentModel.DataAnnotations;

namespace MarsShopee.Web.Models.Auth;

public class LoginViewModel
{
    [Required(ErrorMessage = "請輸入帳號")]
    [Display(Name = "帳號")]
    public string Username { get; set; } = null!;

    [Required(ErrorMessage = "請輸入密碼")]
    [DataType(DataType.Password)]
    [Display(Name = "密碼")]
    public string Password { get; set; } = null!;

    [Required(ErrorMessage = "請輸入驗證碼")]
    [StringLength(6, MinimumLength = 6, ErrorMessage = "驗證碼必須為 6 位數字")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "驗證碼必須為 6 位數字")]
    [Display(Name = "驗證碼")]
    public string CaptchaCode { get; set; } = null!;

    public string? ErrorMessage { get; set; }
}
