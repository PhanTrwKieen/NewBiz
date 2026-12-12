using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewBiz.Models;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace NewBiz.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AccountController : Controller
    {
        private readonly DataContext _context;

        public AccountController(DataContext context)
        {
            _context = context;
        }

        // ==================== TIỆN ÍCH MÃ HÓA & XÁC THỰC MẬT KHẨU ====================

        // Băm mật khẩu chuẩn SHA-256 cho tài khoản tạo mới hoặc đổi mật khẩu
        private static string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(bytes);
        }

        // Băm MD5 để tương thích ngược với các tài khoản cũ trong bảng tblAdminUser
        private static string HashMd5(string password)
        {
            using var md5 = MD5.Create();
            var bytes = md5.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        // Kiểm tra mật khẩu (hỗ trợ SHA-256, MD5 cũ và đánh dấu nâng cấp chuẩn băm)
        private static bool VerifyPassword(string inputPassword, string storedPassword, out bool needsRehash)
        {
            needsRehash = false;
            if (string.IsNullOrWhiteSpace(inputPassword) || string.IsNullOrWhiteSpace(storedPassword))
                return false;

            if (string.Equals(storedPassword, HashPassword(inputPassword), StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (string.Equals(storedPassword, HashMd5(inputPassword), StringComparison.OrdinalIgnoreCase) ||
                storedPassword == inputPassword)
            {
                needsRehash = true;
                return true;
            }

            return false;
        }

        // ==================== ĐĂNG NHẬP / ĐĂNG XUẤT ====================

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string username, string password, bool rememberMe = false, string? returnUrl = null)
        {
            var normalizedInput = (username ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(normalizedInput) || string.IsNullOrEmpty(password))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.";
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            var user = await _context.AdminUsers
                .FirstOrDefaultAsync(u => u.UserName == normalizedInput || u.Email == normalizedInput);

            if (user == null || !VerifyPassword(password, user.Password, out bool needsRehash))
            {
                ViewBag.Error = "Tên đăng nhập hoặc mật khẩu không chính xác.";
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            if (user.IsActive != true)
            {
                ViewBag.Error = "Tài khoản của bạn đang bị khóa. Vui lòng liên hệ Quản trị viên.";
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            // Tự động nâng cấp mật khẩu cũ (MD5/thô) lên SHA-256 và ghi nhận lần đăng nhập cuối
            if (needsRehash)
            {
                user.Password = HashPassword(password);
            }
            user.LastLoginDate = DateTime.Now;
            await _context.SaveChangesAsync();

            var userRole = string.IsNullOrWhiteSpace(user.Role) ? "Admin" : user.Role.Trim();

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserID.ToString()),
                new Claim(ClaimTypes.Name, user.UserName),
                new Claim(ClaimTypes.Email, user.Email ?? string.Empty),
                new Claim(ClaimTypes.Role, userRole)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = rememberMe,
                    ExpiresUtc = rememberMe ? DateTimeOffset.UtcNow.AddDays(7) : DateTimeOffset.UtcNow.AddHours(8)
                });

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            // Điều hướng đúng khu vực theo vai trò
            if (string.Equals(userRole, "Student", StringComparison.OrdinalIgnoreCase))
            {
                return Redirect("/");
            }

            return RedirectToAction("Index", "Home", new { area = "Admin" });
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["SuccessMessage"] = "Bạn đã đăng xuất khỏi hệ thống an toàn.";
            return RedirectToAction(nameof(Login));
        }

        // ==================== QUẢN LÝ TÀI KHOẢN & PHÂN QUYỀN (RBAC) ====================

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var users = await _context.AdminUsers
                .OrderBy(u => u.UserID)
                .ToListAsync();
            return View(users);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult Create()
        {
            return View(new AdminUser { Role = "Editor", IsActive = true });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminUser model)
        {
            model.UserName = (model.UserName ?? string.Empty).Trim();
            model.Email = (model.Email ?? string.Empty).Trim();
            model.FullName = model.FullName?.Trim();
            model.Role = string.IsNullOrWhiteSpace(model.Role) ? "Editor" : model.Role.Trim();

            if (await _context.AdminUsers.AnyAsync(u => u.UserName == model.UserName))
            {
                ModelState.AddModelError("UserName", "Tên đăng nhập này đã tồn tại trong hệ thống.");
            }

            if (await _context.AdminUsers.AnyAsync(u => u.Email == model.Email))
            {
                ModelState.AddModelError("Email", "Email này đã được sử dụng cho tài khoản khác.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.Password = HashPassword(model.Password);
            model.CreatedDate = DateTime.Now;
            model.IsActive ??= true;

            _context.AdminUsers.Add(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Đã cấp tài khoản '{model.UserName}' với vai trò {model.Role}.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var user = await _context.AdminUsers.FindAsync(id);
            if (user == null) return NotFound();
            return View(user);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AdminUser model, string? NewPassword)
        {
            if (id != model.UserID) return BadRequest();

            var existing = await _context.AdminUsers.FindAsync(id);
            if (existing == null) return NotFound();

            var trimmedUserName = (model.UserName ?? string.Empty).Trim();
            var trimmedEmail = (model.Email ?? string.Empty).Trim();

            if (await _context.AdminUsers.AnyAsync(u => u.UserID != id && u.UserName == trimmedUserName))
            {
                ModelState.AddModelError("UserName", "Tên đăng nhập này đã thuộc về tài khoản khác.");
            }

            if (await _context.AdminUsers.AnyAsync(u => u.UserID != id && u.Email == trimmedEmail))
            {
                ModelState.AddModelError("Email", "Email này đã được đăng ký cho tài khoản khác.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            existing.UserName = trimmedUserName;
            existing.FullName = model.FullName?.Trim();
            existing.Email = trimmedEmail;
            existing.Role = string.IsNullOrWhiteSpace(model.Role) ? existing.Role : model.Role.Trim();
            existing.IsActive = model.IsActive ?? true;

            if (!string.IsNullOrWhiteSpace(NewPassword))
            {
                existing.Password = HashPassword(NewPassword);
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã cập nhật thông tin và phân quyền cho '{existing.UserName}'.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var user = await _context.AdminUsers.FindAsync(id);
            if (user == null) return NotFound();

            if (string.Equals(user.UserName, User.Identity?.Name, StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] = "Không thể tự khóa tài khoản đang đăng nhập.";
                return RedirectToAction(nameof(Index));
            }

            user.IsActive = !(user.IsActive == true);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = user.IsActive == true
                ? $"Đã mở khóa tài khoản '{user.UserName}'."
                : $"Đã khóa tài khoản '{user.UserName}'.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _context.AdminUsers.FindAsync(id);
            if (user == null) return NotFound();

            if (string.Equals(user.UserName, User.Identity?.Name, StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] = "Không thể tự xóa tài khoản đang đăng nhập.";
                return RedirectToAction(nameof(Index));
            }

            _context.AdminUsers.Remove(user);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Đã xóa tài khoản '{user.UserName}' khỏi hệ thống.";
            return RedirectToAction(nameof(Index));
        }
    }
}