using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewBiz.Models;
using NewBiz.Utilities;

namespace NewBiz.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class CategoryController : Controller
    {
        private readonly DataContext _context;

        public CategoryController(DataContext context)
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

        // 1. Hiển thị danh sách danh mục học liệu / môn học
        public async Task<IActionResult> Index()
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            var categories = await _context.Set<Category>().ToListAsync();
            return View(categories);
        }

        // 2. Giao diện Thêm mới danh mục (GET)
        [HttpGet]
        public IActionResult Create()
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            return View();
        }

        // 3. Xử lý Thêm mới danh mục (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Category category)
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            if (ModelState.IsValid)
            {
                category.IsActive = true;
                _context.Set<Category>().Add(category);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(category);
        }

        // 4. CHỈNH SỬA DANH MỤC (EDIT - GET)
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            if (id == null) return NotFound();

            var category = await _context.Set<Category>().FindAsync(id);
            if (category == null) return NotFound();

            return View(category);
        }

        // 5. XỬ LÝ LƯU CHỈNH SỬA DANH MỤC (EDIT - POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Category category)
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            if (id != category.CategoryID)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Set<Category>().Update(category);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CategoryExists(category.CategoryID))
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
            return View(category);
        }

        // 6. XÓA DANH MỤC (POST)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            var cat = await _context.Set<Category>().FindAsync(id);
            if (cat != null)
            {
                _context.Set<Category>().Remove(cat);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool CategoryExists(int id)
        {
            return _context.Set<Category>().Any(e => e.CategoryID == id);
        }
    }
}