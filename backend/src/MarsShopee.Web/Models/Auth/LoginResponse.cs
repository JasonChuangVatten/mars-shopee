namespace MarsShopee.Web.Models.Auth;

public class LoginResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = null!;
    public string? RedirectUrl { get; set; }
}
