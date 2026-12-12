using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewBiz.Models;
using NewBiz.Utilities;

namespace NewBiz.Controllers
{
    public class DocumentController : Controller
    {
        private readonly DataContext _context;
        private readonly IWebHostEnvironment _env;

        public DocumentController(DataContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        private string? ResolveExistingFilePath(string? rawPath)
        {
            if (string.IsNullOrWhiteSpace(rawPath) || rawPath == "#")
                return null;

            string cleanRelative = rawPath.TrimStart('~', '/').Replace('/', Path.DirectorySeparatorChar);
            string fullPath = Path.GetFullPath(Path.Combine(_env.WebRootPath, cleanRelative));
            string rootWithSep = Path.GetFullPath(_env.WebRootPath) + Path.DirectorySeparatorChar;

            if (!fullPath.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase))
                return null;

            return System.IO.File.Exists(fullPath) ? fullPath : null;
        }

        // 1. Danh sách, tìm kiếm, lọc danh mục, lọc định dạng, sắp xếp và phân trang phía Server
        public async Task<IActionResult> Index(string? searchString, int? categoryId, string? fileType, string sort = "newest", int? page = 1)
        {
            ViewBag.Categories = await _context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive == true)
                .OrderBy(c => c.Order ?? 0)
                .ThenBy(c => c.CategoryName)
                .ToListAsync();

            ViewBag.CurrentSearch = searchString;
            ViewBag.CurrentCategory = categoryId;
            ViewBag.CurrentFileType = fileType;
            ViewBag.CurrentSort = sort;

            var documents = _context.Documents
                .Include(d => d.Category)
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

            if (!string.IsNullOrWhiteSpace(fileType))
            {
                string ext = fileType.StartsWith(".") ? fileType.ToLower() : "." + fileType.ToLower();
                documents = documents.Where(d => d.FilePath != null && d.FilePath.ToLower().EndsWith(ext));
            }

            documents = sort switch
            {
                "downloads" => documents.OrderByDescending(d => d.DownloadCount).ThenByDescending(d => d.Id),
                "title" => documents.OrderBy(d => d.Title),
                _ => documents.OrderByDescending(d => d.Id)
            };

            var pagedDocuments = await PaginatedList<Document>.CreateAsync(documents, page ?? 1, 9);
            return View(pagedDocuments);
        }

        // 2. Trang chi tiết tài liệu + tài liệu liên quan + điểm đánh giá trung bình
        [HttpGet("/Document/Details/{id}")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var document = await _context.Documents
                .Include(d => d.Category)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (document == null)
                return NotFound();

            ViewBag.RelatedDocuments = await _context.Documents
                .AsNoTracking()
                .Where(d => d.Id != document.Id && d.CategoryId == document.CategoryId)
                .OrderByDescending(d => d.DownloadCount)
                .Take(3)
                .ToListAsync();

            var reviewRatings = await _context.DocumentReviews
                .AsNoTracking()
                .Where(r => r.DocumentID == document.Id)
                .Select(r => r.Rating)
                .ToListAsync();

            ViewBag.TotalReviews = reviewRatings.Count;
            ViewBag.AverageRating = reviewRatings.Count > 0 ? Math.Round(reviewRatings.Average(), 1) : 0.0;

            return View(document);
        }

        // 3. Xem trước tệp trực tuyến (PDF / Hình ảnh) trực tiếp trên trình duyệt
        [HttpGet("/Document/Preview/{id}")]
        public async Task<IActionResult> Preview(int id)
        {
            var doc = await _context.Documents.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
            if (doc == null)
                return NotFound();

            string? resolvedPath = ResolveExistingFilePath(doc.FilePath);
            if (resolvedPath == null)
            {
                TempData["ErrorMessage"] = "Tệp tài liệu hiện chưa có sẵn để xem trước.";
                return RedirectToAction(nameof(Details), new { id = doc.Id });
            }

            string ext = Path.GetExtension(resolvedPath).ToLowerInvariant();
            string contentType = ext switch
            {
                ".pdf" => "application/pdf",
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".txt" => "text/plain; charset=utf-8",
                _ => "application/octet-stream"
            };

            if (contentType == "application/octet-stream")
            {
                return RedirectToAction(nameof(Download), new { id = doc.Id });
            }

            return PhysicalFile(resolvedPath, contentType);
        }

        // 4. Tải file an toàn và chỉ tăng lượt tải khi tệp tồn tại thật
        public async Task<IActionResult> Download(int id)
        {
            var doc = await _context.Documents.FindAsync(id);
            if (doc == null)
                return NotFound();

            string? resolvedPath = ResolveExistingFilePath(doc.FilePath);
            if (resolvedPath != null)
            {
                doc.DownloadCount += 1;
                await _context.SaveChangesAsync();

                string fileName = Path.GetFileName(resolvedPath);
                return PhysicalFile(resolvedPath, "application/octet-stream", fileName);
            }

            TempData["ErrorMessage"] = "Tệp tài liệu hiện chưa có sẵn hoặc đã bị gỡ khỏi máy chủ.";
            return RedirectToAction(nameof(Details), new { id = doc.Id });
        }
    }
}