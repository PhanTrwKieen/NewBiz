using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NewBiz.Areas.Admin.Filters;
using NewBiz.Models;

namespace NewBiz.Areas.Admin.Controllers
{
    [Area("Admin")]
    [AdminAuthorize]
    public class DocumentController : Controller
    {
        private readonly DataContext _context;
        private readonly IWebHostEnvironment _env;

        public DocumentController(DataContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        private async Task LoadCategoriesAsync(int? selectedId = null)
        {
            var categories = await _context.Categories
                .AsNoTracking()
                .OrderBy(c => c.Order ?? 0)
                .ThenBy(c => c.CategoryName)
                .ToListAsync();

            ViewBag.CategoryList = new SelectList(categories, "CategoryID", "CategoryName", selectedId);
        }

        private async Task<string?> SaveUploadedFileAsync(IFormFile? file)
        {
            if (file == null || file.Length == 0) return null;

            string[] allowedExt = { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".zip", ".rar", ".txt" };
            string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExt.Contains(ext)) return null;

            string folder = Path.Combine(_env.WebRootPath, "uploads", "documents");
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            string fileName = $"{Guid.NewGuid():N}{ext}";
            string fullPath = Path.Combine(folder, fileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return $"/uploads/documents/{fileName}";
        }

        public async Task<IActionResult> Index(string? searchString)
        {
            ViewBag.CategoryMap = await _context.Categories
                .AsNoTracking()
                .ToDictionaryAsync(c => c.CategoryID, c => c.CategoryName ?? $"Danh mục #{c.CategoryID}");

            var documents = _context.Documents.AsQueryable();
            if (!string.IsNullOrWhiteSpace(searchString))
            {
                documents = documents.Where(s => s.Title != null && s.Title.Contains(searchString));
            }
            return View(await documents.OrderByDescending(d => d.Id).ToListAsync());
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadCategoriesAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Document document, IFormFile? uploadFile)
        {
            if (uploadFile != null && uploadFile.Length > 0)
            {
                var savedPath = await SaveUploadedFileAsync(uploadFile);
                if (savedPath == null)
                {
                    ModelState.AddModelError("", "Định dạng tệp không hợp lệ (chỉ hỗ trợ PDF, Office, ZIP, RAR).");
                }
                else
                {
                    document.FilePath = savedPath;
                }
            }

            if (ModelState.IsValid)
            {
                document.DownloadCount = 0;
                document.CreatedDate = DateTime.Now;
                if (string.IsNullOrWhiteSpace(document.FileUrl))
                {
                    document.FileUrl = document.FilePath ?? "#";
                }

                _context.Documents.Add(document);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            await LoadCategoriesAsync(document.CategoryId);
            return View(document);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var document = await _context.Documents.FindAsync(id);
            if (document == null) return NotFound();

            await LoadCategoriesAsync(document.CategoryId);
            return View(document);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Document document, IFormFile? uploadFile)
        {
            if (id != document.Id) return NotFound();

            if (uploadFile != null && uploadFile.Length > 0)
            {
                var savedPath = await SaveUploadedFileAsync(uploadFile);
                if (savedPath == null)
                {
                    ModelState.AddModelError("", "Định dạng tệp không hợp lệ (chỉ hỗ trợ PDF, Office, ZIP, RAR).");
                }
                else
                {
                    document.FilePath = savedPath;
                }
            }

            if (ModelState.IsValid)
            {
                var existing = await _context.Documents.FindAsync(id);
                if (existing == null) return NotFound();

                existing.Title = document.Title;
                existing.CategoryId = document.CategoryId;
                existing.Description = document.Description;
                existing.SharedBy = document.SharedBy;
                if (!string.IsNullOrWhiteSpace(document.FilePath))
                {
                    existing.FilePath = document.FilePath;
                }
                if (!string.IsNullOrWhiteSpace(document.FileUrl))
                {
                    existing.FileUrl = document.FileUrl;
                }

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            await LoadCategoriesAsync(document.CategoryId);
            return View(document);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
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