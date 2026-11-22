using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewBiz.Models;

namespace NewBiz.Controllers
{
    public class DocumentController : Controller
    {
        private readonly DataContext _context;

        public DocumentController(DataContext context)
        {
            _context = context;
        }

        // 1. Trang danh sách, tìm kiếm, lọc theo danh mục và sắp xếp tài liệu
        public async Task<IActionResult> Index(string? searchString, int? categoryId, string sort = "newest")
        {
            ViewBag.Categories = await _context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive == true)
                .OrderBy(c => c.CategoryName)
                .ToListAsync();

            ViewBag.CurrentSearch = searchString;
            ViewBag.CurrentCategory = categoryId;
            ViewBag.CurrentSort = sort;

            var documents = _context.Documents
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                string keyword = searchString.Trim().ToLower();
                documents = documents.Where(s =>
                    (s.Title != null && s.Title.ToLower().Contains(keyword)) ||
                    (s.Description != null && s.Description.ToLower().Contains(keyword)) ||
                    (s.SharedBy != null && s.SharedBy.ToLower().Contains(keyword)));
            }

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                documents = documents.Where(d => d.CategoryId == categoryId.Value);
            }

            documents = sort switch
            {
                "downloads" => documents.OrderByDescending(d => d.DownloadCount).ThenByDescending(d => d.Id),
                "title" => documents.OrderBy(d => d.Title),
                _ => documents.OrderByDescending(d => d.Id)
            };

            return View(await documents.ToListAsync());
        }

        // 2. Trang hiển thị chi tiết tài liệu và khung xem trước PDF
        [HttpGet("/Document/Details/{id}")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var document = await _context.Documents
                .FirstOrDefaultAsync(m => m.Id == id);

            if (document == null)
            {
                return NotFound();
            }

            return View(document);
        }

        // 3. Action xử lý tải xuống file và tự động tăng số lượt tải
        public async Task<IActionResult> Download(int id)
        {
            var doc = await _context.Set<Document>().FindAsync(id);
            if (doc == null)
            {
                return NotFound();
            }

            doc.DownloadCount += 1;
            _context.Update(doc);
            await _context.SaveChangesAsync();

            if (string.IsNullOrEmpty(doc.FilePath) || doc.FilePath == "#")
            {
                string defaultPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "sample.pdf");
                if (System.IO.File.Exists(defaultPath))
                {
                    byte[] fileBytesBytes = await System.IO.File.ReadAllBytesAsync(defaultPath);
                    return File(fileBytesBytes, "application/pdf", $"{doc.Title}.pdf");
                }
                return Redirect("https://www.w3.org/WAI/ER/tests/xhtml/testfiles/resources/pdf/dummy.pdf");
            }

            if (doc.FilePath.StartsWith("/"))
            {
                string filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", doc.FilePath.TrimStart('/'));
                if (System.IO.File.Exists(filePath))
                {
                    byte[] fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
                    string fileName = Path.GetFileName(filePath);
                    return File(fileBytes, "application/octet-stream", fileName);
                }
            }

            return Redirect(doc.FilePath);
        }
    }
}