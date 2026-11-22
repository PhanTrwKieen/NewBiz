using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using NewBiz.Areas.Admin.Models;
using NewBiz.Models;
using NewBiz.Utilities;

namespace NewBiz.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class MenuController : Controller
    {
        private readonly DataContext _context;

        public MenuController(DataContext context)
        {
            _context = context;
        }

        private IActionResult? EnsureLoggedIn()
        {
            if (!Functions.IsLogin())
            {
                return RedirectToAction("Index", "Login", new { area = "Admin" });
            }
            return null;
        }

        public IActionResult Index()
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            var menuList = _context.tblAdminMenu.OrderBy(m => m.AdminMenuID).ToList();
            return View(menuList);
        }

        [HttpGet]
        public IActionResult Create()
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            var mnList = (from m in _context.tblAdminMenu
                          select new SelectListItem
                          {
                              Text = (m.ItemLevel == 1) ? m.ItemName : "-- " + m.ItemName,
                              Value = m.AdminMenuID.ToString()
                          }).ToList();

            mnList.Insert(0, new SelectListItem { Text = "--- select ---", Value = "0" });
            ViewBag.mnList = mnList;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(AdminMenu mn)
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            if (ModelState.IsValid)
            {
                _context.tblAdminMenu.Add(mn);
                _context.SaveChanges();
                return RedirectToAction(nameof(Index));
            }
            return View(mn);
        }

        [HttpGet]
        public IActionResult Edit(long? id)
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            if (id == null || id == 0)
            {
                return NotFound();
            }

            var mn = _context.tblAdminMenu.Find(id);
            if (mn == null)
            {
                return NotFound();
            }

            var mnList = (from m in _context.tblAdminMenu
                          select new SelectListItem
                          {
                              Text = (m.ItemLevel == 1) ? m.ItemName : "-- " + m.ItemName,
                              Value = m.AdminMenuID.ToString()
                          }).ToList();

            mnList.Insert(0, new SelectListItem { Text = "--- select ---", Value = "0" });
            ViewBag.mnList = mnList;

            return View(mn);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(AdminMenu mn)
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            if (ModelState.IsValid)
            {
                _context.tblAdminMenu.Update(mn);
                _context.SaveChanges();
                return RedirectToAction(nameof(Index));
            }
            return View(mn);
        }

        [HttpGet]
        public IActionResult Delete(long? id)
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            if (id == null || id == 0)
            {
                return NotFound();
            }

            var mn = _context.tblAdminMenu.Find(id);
            if (mn == null)
            {
                return NotFound();
            }

            return View(mn);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(long id)
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            var delMenu = _context.tblAdminMenu.Find(id);
            if (delMenu == null)
            {
                return NotFound();
            }

            _context.tblAdminMenu.Remove(delMenu);
            _context.SaveChanges();
            return RedirectToAction(nameof(Index));
        }
    }
}