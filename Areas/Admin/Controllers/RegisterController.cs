using Microsoft.AspNetCore.Mvc;
using NewBiz.Models;
using NewBiz.Utilities;

namespace NewBiz.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class RegisterController : Controller
    {
        private readonly DataContext _context;

        public RegisterController(DataContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(AdminUser user)
        {
            if (string.IsNullOrWhiteSpace(user.UserName) || string.IsNullOrWhiteSpace(user.Password) || string.IsNullOrWhiteSpace(user.Email))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ Tên tài khoản, Email và Mật khẩu!";
                return View(user);
            }

            if (ModelState.IsValid)
            {
                var checkUser = _context.AdminUsers.FirstOrDefault(m => m.UserName == user.UserName || m.Email == user.Email);
                if (checkUser != null)
                {
                    ViewBag.Error = "Tên tài khoản hoặc Email này đã tồn tại!";
                    return View(user);
                }

                // Giữ nguyên mã hóa MD5 và gán mặc định quyền Student cho đăng ký ngoài
                user.Password = Functions.MD5Hash(user.Password);
                user.IsActive = true;
                user.CreatedDate = DateTime.Now;
                user.Role = "Student";

                _context.AdminUsers.Add(user);
                _context.SaveChanges();

                TempData["Success"] = "Đăng ký tài khoản thành công! Vui lòng đăng nhập.";
                return RedirectToAction("Index", "Login", new { area = "Admin" });
            }
            return View(user);
        }
    }
}