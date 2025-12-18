using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MarsShopee.Web.Filters;

public class RequireSessionAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var userId = context.HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
        {
            if (context.HttpContext.Request.Path.StartsWithSegments("/api"))
            {
                context.Result = new UnauthorizedObjectResult(new
                {
                    success = false,
                    message = "未登入或 Session 已逾時，請重新登入"
                });
            }
            else
            {
                context.Result = new RedirectToActionResult("Login", "Auth", null);
            }
        }

        base.OnActionExecuting(context);
    }
}
