using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewBiz.Models;
using NewBiz.Utilities;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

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

        private static string HashSha256(string input)
        {
            using var sha256 = SHA256.Create();
            return Convert.ToHexString(sha256.ComputeHash(Encoding.UTF8.GetBytes(input)));
        }

        private static bool IsPasswordValid(string rawPassword, string storedPassword)
        {
            if (string.IsNullOrWhiteSpace(rawPassword) || string.IsNullOrWhiteSpace(storedPassword))
                return false;

            string md5Hash = Functions.MD5Hash(rawPassword);
            string sha256Hash = HashSha256(rawPassword);

            return string.Equals(storedPassword, md5Hash, StringComparison.OrdinalIgnoreCase)
                || string.Equals(storedPassword, sha256Hash, StringComparison.OrdinalIgnoreCase);
        }

        private async Task SignInUserAsync(AdminUser account, string role)
        {
            HttpContext.Session.SetString("AdminName", account.UserName ?? string.Empty);
            HttpContext.Session.SetString("AdminEmail", account.Email ?? string.Empty);
            HttpContext.Session.SetString("AdminRole", role);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, account.UserID.ToString()),
                new Claim(ClaimTypes.Name, account.UserName ?? string.Empty),
                new Claim(ClaimTypes.Email, account.Email ?? string.Empty),
                new Claim(ClaimTypes.Role, role)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(30)
                });
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Index(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(AdminUser user, string? returnUrl = null)
        {
            if (string.IsNullOrWhiteSpace(user.UserName) || string.IsNullOrWhiteSpace(user.Password))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ thông tin!";
                ViewBag.ReturnUrl = returnUrl;
                return View(user);
            }

            string loginInput = user.UserName.Trim();
            var account = await _context.AdminUsers
                .FirstOrDefaultAsync(m => m.UserName == loginInput || m.Email == loginInput);

            if (account == null || !IsPasswordValid(user.Password, account.Password))
            {
                ViewBag.Error = "Tài khoản hoặc mật khẩu không chính xác!";
                ViewBag.ReturnUrl = returnUrl;
                return View(user);
            }

            if (account.IsActive != true)
            {
                ViewBag.Error = "Tài khoản của bạn đang bị khóa!";
                ViewBag.ReturnUrl = returnUrl;
                return View(user);
            }

            string role = string.IsNullOrWhiteSpace(account.Role)
                ? (account.UserName == "KienPhan" ? "Admin" : "Student")
                : account.Role.Trim();

            account.LastLoginDate = DateTime.Now;
            await _context.SaveChangesAsync();

            await SignInUserAsync(account, role);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(role, "Editor", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("Index", "Home", new { area = "Admin" });
            }

            return RedirectToAction("Index", "Home", new { area = "" });
        }

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home", new { area = "" });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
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
                var checkUser = await _context.AdminUsers.FirstOrDefaultAsync(m =>
                    m.Email == email &&
                    m.IsActive == true &&
                    (m.Role == "Admin" || m.UserName == "KienPhan"));

                if (checkUser != null)
                {
                    checkUser.LastLoginDate = DateTime.Now;
                    await _context.SaveChangesAsync();

                    await SignInUserAsync(checkUser, "Admin");
                    return RedirectToAction("Index", "Home", new { area = "Admin" });
                }

                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                TempData["Error"] = "Tài khoản Google này không có quyền truy cập trang quản trị!";
                return RedirectToAction("Index", "Login", new { area = "Admin" });
            }

            return RedirectToAction("Index", "Login", new { area = "Admin" });
        }
    }
}