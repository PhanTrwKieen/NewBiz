using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewBiz.Models;
using NewBiz.Utilities;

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

        // 1. Hiển thị danh sách tài khoản
        public async Task<IActionResult> Index()
        {
            if (!Functions.IsLogin())
            {
                return RedirectToAction("Index", "Login");
            }

            var users = await _context.AdminUsers.ToListAsync();
            return View(users);
        }

        // 2. Giao diện thêm mới (GET)
        [HttpGet]
        public IActionResult Create()
        {
            if (!Functions.IsLogin())
            {
                return RedirectToAction("Index", "Login");
            }
            return View();
        }

        // 3. Xử lý thêm mới tài khoản vào SQL Server (POST - Có mã hóa MD5)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminUser user)
        {
            if (!Functions.IsLogin())
            {
                return RedirectToAction("Index", "Login");
            }

            if (ModelState.IsValid)
            {
                user.IsActive = true;
                user.CreatedDate = DateTime.Now;

                // Mã hóa mật khẩu trước khi lưu để khớp với hàm đăng nhập
                if (!string.IsNullOrEmpty(user.Password))
                {
                    user.Password = Functions.MD5Hash(user.Password);
                }

                _context.AdminUsers.Add(user);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(user);
        }

        // 4. Giao diện Chỉnh sửa tài khoản (GET)
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            if (!Functions.IsLogin())
            {
                return RedirectToAction("Index", "Login");
            }

            var user = await _context.AdminUsers.FindAsync(id);
            if (user == null)
            {
                return NotFound();
            }
            return View(user);
        }

        // 5. Xử lý Chỉnh sửa tài khoản (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AdminUser user, string? NewPassword)
        {
            if (!Functions.IsLogin())
            {
                return RedirectToAction("Index", "Login");
            }

            if (id != user.UserID)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var existingUser = await _context.AdminUsers.FindAsync(id);
                    if (existingUser == null)
                    {
                        return NotFound();
                    }

                    existingUser.UserName = user.UserName;
                    existingUser.Email = user.Email;
                    existingUser.IsActive = user.IsActive;

                    // Nếu nhập mật khẩu mới thì tiến hành mã hóa và cập nhật
                    if (!string.IsNullOrEmpty(NewPassword))
                    {
                        existingUser.Password = Functions.MD5Hash(NewPassword);
                    }

                    _context.Update(existingUser);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.AdminUsers.Any(e => e.UserID == id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(user);
        }

        // 6. Xóa tài khoản
        public async Task<IActionResult> Delete(int id)
        {
            if (!Functions.IsLogin())
            {
                return RedirectToAction("Index", "Login");
            }

            var user = await _context.AdminUsers.FindAsync(id);
            if (user != null)
            {
                _context.AdminUsers.Remove(user);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}