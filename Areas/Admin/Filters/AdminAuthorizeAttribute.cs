using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace NewBiz.Areas.Admin.Filters
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class AdminAuthorizeAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var session = context.HttpContext.Session;
            var adminName = session.GetString("AdminName");
            var adminRole = session.GetString("AdminRole");

            // Chưa đăng nhập -> chuyển về trang đăng nhập Admin
            if (string.IsNullOrWhiteSpace(adminName))
            {
                context.Result = new RedirectToActionResult("Index", "Login", new { area = "Admin" });
                return;
            }

            // Đã đăng nhập nhưng không phải quyền Admin -> đẩy về trang sinh viên
            if (!string.Equals(adminRole, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                context.Result = new RedirectToActionResult("Index", "Home", new { area = "" });
                return;
            }

            base.OnActionExecuting(context);
        }
    }
}