using MarsShopee.Web.Models.Auth;
using MarsShopee.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace MarsShopee.Web.Controllers;

public class AuthController : Controller
{
    private readonly ILogger<AuthController> _logger;
    private readonly AuthService _authService;

    public AuthController(
        ILogger<AuthController> logger,
        AuthService authService)
    {
        _logger = logger;
        _authService = authService;
    }

    [HttpGet]
    [Route("/Auth/Login")]
    public IActionResult Login()
    {
        // 檢查是否已登入
        var userId = HttpContext.Session.GetInt32("UserId");
        if (userId.HasValue)
        {
            // 已登入，重新導向至商品列表
            _logger.LogInformation("User already logged in, redirecting to Products");
            return RedirectToAction("Index", "Products");
        }

        return View(new LoginViewModel());
    }

    [HttpPost]
    [Route("/Auth/Logout")]
    public IActionResult Logout()
    {
        try
        {
            _authService.ClearSession(HttpContext.Session);
            _logger.LogInformation("User logged out successfully");
            
            // 登出後重定向到登入頁面
            return RedirectToAction("Login", "Auth");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Logout failed");
            TempData["Error"] = "登出失敗，請重試";
            return RedirectToAction("Index", "Products");
        }
    }
}
