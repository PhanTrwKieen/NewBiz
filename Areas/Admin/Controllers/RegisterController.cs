using Microsoft.AspNetCore.Mvc;
using NewBiz.Areas.Admin.Models;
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

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(AdminUser user)
        {
            if (ModelState.IsValid)
            {
                var check = _context.AdminUsers.FirstOrDefault(m => m.UserName == user.UserName);
                if (check != null)
                {
                    ViewBag.Error = "Tên tài khoản này đã tồn tại!";
                    return View(user);
                }

                user.Password = Functions.MD5Hash(user.Password!);
                user.IsActive = true;
                user.CreatedDate = DateTime.Now;

                _context.AdminUsers.Add(user);
                _context.SaveChanges();

                TempData["Success"] = "Đăng ký thành công! Vui lòng đăng nhập.";
                return RedirectToAction("Index", "Login");
            }
            return View(user);
        }
    }
}