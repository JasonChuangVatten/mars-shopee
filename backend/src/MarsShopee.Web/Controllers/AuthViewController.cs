using MarsShopee.Web.Models.Auth;
using Microsoft.AspNetCore.Mvc;

namespace MarsShopee.Web.Controllers;

public class AuthViewController : Controller
{
    [HttpGet("/Auth/Login")]
    public IActionResult Login()
    {
        return View(new LoginViewModel());
    }
}
