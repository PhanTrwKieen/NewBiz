// Areas/Admin/Controllers/MenuController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using NewBiz.Areas.Admin.Filters;
using NewBiz.Areas.Admin.Models;
using NewBiz.Models;

namespace NewBiz.Areas.Admin.Controllers
{
    [Area("Admin")]
    [AdminAuthorize]
    public class MenuController : Controller
    {
        private readonly DataContext _context;

        public MenuController(DataContext context)
        {
            _context = context;
        }

        private void LoadParentMenus(long? excludeId = null)
        {
            var mnList = _context.tblAdminMenu
                .Where(m => excludeId == null || m.AdminMenuID != excludeId)
                .OrderBy(m => m.ItemOrder ?? 0)
                .Select(m => new SelectListItem
                {
                    Text = (m.ItemLevel == 1) ? m.ItemName : "-- " + m.ItemName,
                    Value = m.AdminMenuID.ToString()
                }).ToList();

            mnList.Insert(0, new SelectListItem { Text = "--- Menu gốc (Không có cha) ---", Value = "0" });
            ViewBag.mnList = mnList;
        }

        public IActionResult Index()
        {
            var menuList = _context.tblAdminMenu.OrderBy(m => m.ItemOrder ?? 0).ThenBy(m => m.AdminMenuID).ToList();
            return View(menuList);
        }

        [HttpGet]
        public IActionResult Create()
        {
            LoadParentMenus();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(AdminMenu mn)
        {
            if (ModelState.IsValid)
            {
                _context.tblAdminMenu.Add(mn);
                _context.SaveChanges();
                return RedirectToAction(nameof(Index));
            }
            LoadParentMenus();
            return View(mn);
        }

        [HttpGet]
        public IActionResult Edit(long? id)
        {
            if (id == null || id == 0) return NotFound();
            var mn = _context.tblAdminMenu.Find(id);
            if (mn == null) return NotFound();

            LoadParentMenus(id);
            return View(mn);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(AdminMenu mn)
        {
            if (ModelState.IsValid)
            {
                _context.tblAdminMenu.Update(mn);
                _context.SaveChanges();
                return RedirectToAction(nameof(Index));
            }
            LoadParentMenus(mn.AdminMenuID);
            return View(mn);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(long id)
        {
            var delMenu = _context.tblAdminMenu.Find(id);
            if (delMenu != null)
            {
                _context.tblAdminMenu.Remove(delMenu);
                _context.SaveChanges();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}