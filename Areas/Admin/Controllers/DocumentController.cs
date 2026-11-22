using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewBiz.Models;
using NewBiz.Utilities;

namespace NewBiz.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class DocumentController : Controller
    {
        private readonly DataContext _context;

        public DocumentController(DataContext context)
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

        // 1. Danh sách tài liệu Admin
        public async Task<IActionResult> Index(string? searchString)
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            var documents = from d in _context.Documents select d;
            if (!string.IsNullOrWhiteSpace(searchString))
            {
                documents = documents.Where(s => s.Title != null && s.Title.Contains(searchString));
            }
            return View(await documents.ToListAsync());
        }

        // 2. Thêm mới (GET)
        [HttpGet]
        public IActionResult Create()
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            return View();
        }

        // 3. Thêm mới (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Document document)
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            document.DownloadCount = 0;
            document.CreatedDate = DateTime.Now;
            if (string.IsNullOrEmpty(document.FileUrl))
            {
                document.FileUrl = "#";
            }

            if (ModelState.IsValid)
            {
                _context.Add(document);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(document);
        }

        // 4. Chỉnh sửa (GET)
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            if (id == null) return NotFound();

            var document = await _context.Documents.FindAsync(id);
            if (document == null) return NotFound();

            return View(document);
        }

        // 5. Chỉnh sửa (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Document document)
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            if (id != document.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(document);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Documents.Any(e => e.Id == document.Id))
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
            return View(document);
        }

        // 6. Xóa tài liệu
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            var document = await _context.Documents.FindAsync(id);
            if (document != null)
            {
                _context.Documents.Remove(document);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}