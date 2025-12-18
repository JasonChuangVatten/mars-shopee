using Microsoft.AspNetCore.Mvc;

namespace MarsShopee.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        // 檢查是否已登入
        var username = HttpContext.Session.GetString("Username");

        if (string.IsNullOrEmpty(username))
        {
            // 未登入，導向登入頁面
            return RedirectToAction("Login", "Auth");
        }

        // 已登入，導向商品列表頁面
        return RedirectToAction("Index", "Products");
    }
}
