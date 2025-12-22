using MarsShopee.Web.Models.Auth;
using Microsoft.AspNetCore.Mvc;

namespace MarsShopee.Web.Controllers;

public class AuthController : Controller
{
    private readonly ILogger<AuthController> _logger;

    public AuthController(ILogger<AuthController> logger)
    {
        _logger = logger;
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
}
