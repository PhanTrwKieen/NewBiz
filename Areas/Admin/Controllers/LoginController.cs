using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NewBiz.Areas.Admin.Models;
using NewBiz.Models;
using NewBiz.Utilities;
using System.Security.Claims;

namespace NewBiz.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class LoginController : Controller
    {
        private readonly DataContext _context;

        public LoginController(DataContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(AdminUser user)
        {
            if (string.IsNullOrEmpty(user.UserName) || string.IsNullOrEmpty(user.Password))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ thông tin!";
                return View(user);
            }

            string pwHash = Functions.MD5Hash(user.Password);

            var checkLogin = _context.AdminUsers.FirstOrDefault(m =>
                m.UserName == user.UserName &&
                m.Password == pwHash &&
                m.IsActive == true);

            if (checkLogin == null)
            {
                ViewBag.Error = "Tài khoản hoặc mật khẩu không chính xác!";
                return View(user);
            }

            HttpContext.Session.SetString("AdminName", checkLogin.UserName ?? string.Empty);

            Functions.USER_NAME = checkLogin.UserName ?? string.Empty;
            Functions.EMAIL = checkLogin.Email ?? string.Empty;

            if (checkLogin.UserName == "KienPhan")
            {
                return RedirectToAction("Index", "Home", new { area = "Admin" });
            }
            else
            {
                return RedirectToAction("Index", "Home", new { area = "" });
            }
        }

        [HttpGet]
        public IActionResult Logout()
        {
            HttpContext.Session.Remove("AdminName");
            HttpContext.Session.Clear();

            Functions.USER_NAME = string.Empty;
            Functions.EMAIL = string.Empty;

            return RedirectToAction("Index", "Home", new { area = "" });
        }

        [HttpPost]
        [AllowAnonymous]
        public IActionResult ExternalLogin(string provider)
        {
            var redirectUrl = Url.Action("ExternalLoginCallback", "Login", new { Area = "Admin" });
            var authenticationProperties = new AuthenticationProperties { RedirectUri = redirectUrl };
            return Challenge(authenticationProperties, provider);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> ExternalLoginCallback()
        {
            var result = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            var emailClaim = result.Principal?.FindFirst(ClaimTypes.Email);

            if (emailClaim != null)
            {
                string email = emailClaim.Value;

                var checkUser = _context.AdminUsers.FirstOrDefault(m => m.Email == email && m.UserName == "KienPhan");
                if (checkUser != null)
                {
                    HttpContext.Session.SetString("AdminName", checkUser.UserName ?? string.Empty);
                    Functions.USER_NAME = checkUser.UserName ?? string.Empty;
                    Functions.EMAIL = checkUser.Email ?? string.Empty;
                    return RedirectToAction("Index", "Home", new { area = "Admin" });
                }
                else
                {
                    TempData["Error"] = "Tài khoản Google này không có quyền truy cập trang quản trị!";
                    return RedirectToAction("Index", "Login", new { area = "Admin" });
                }
            }

            return RedirectToAction("Index", "Login", new { area = "Admin" });
        }
    }
}