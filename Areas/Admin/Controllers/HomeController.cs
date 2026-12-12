using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewBiz.Areas.Admin.Filters;
using NewBiz.Models;

namespace NewBiz.Areas.Admin.Controllers
{
    [Area("Admin")]
    [AdminAuthorize]
    public class HomeController : Controller
    {
        private readonly DataContext _context;

        public HomeController(DataContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.TotalDocuments = await _context.Documents.CountAsync();
            ViewBag.TotalDownloads = await _context.Documents.SumAsync(d => (int?)d.DownloadCount) ?? 0;
            ViewBag.TotalCategories = await _context.Categories.CountAsync();
            ViewBag.TotalPosts = await _context.AdminPosts.CountAsync();
            ViewBag.TotalUsers = await _context.AdminUsers.CountAsync();
            ViewBag.ActiveUsers = await _context.AdminUsers.CountAsync(u => u.IsActive == true);
            ViewBag.UnreadContacts = await _context.tblContacts.CountAsync(c => !c.IsRead);

            // Top 5 tài liệu có lượt tải cao nhất (phục vụ biểu đồ cột)
            ViewBag.TopDownloadedDocs = await _context.Documents
                .AsNoTracking()
                .OrderByDescending(d => d.DownloadCount)
                .ThenByDescending(d => d.Id)
                .Take(5)
                .Select(d => new { d.Title, d.DownloadCount })
                .ToListAsync();

            // Thống kê số lượng tài liệu theo từng danh mục môn học
            var categories = await _context.Categories.AsNoTracking().ToListAsync();
            var docCountsByCat = await _context.Documents
                .AsNoTracking()
                .GroupBy(d => d.CategoryId)
                .Select(g => new { CategoryId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.CategoryId, x => x.Count);

            ViewBag.CategoryStats = categories.Select(c => new
            {
                c.CategoryID,
                Name = c.CategoryName ?? $"Danh mục #{c.CategoryID}",
                Count = docCountsByCat.TryGetValue(c.CategoryID, out var cnt) ? cnt : 0
            }).ToList();

            // 5 phản hồi mới nhất
            ViewBag.RecentContacts = await _context.tblContacts
                .AsNoTracking()
                .OrderByDescending(c => c.CreatedDate)
                .Take(5)
                .ToListAsync();

            var recentDocuments = await _context.Documents
                .Include(d => d.Category)
                .AsNoTracking()
                .OrderByDescending(d => d.Id)
                .Take(5)
                .ToListAsync();

            return View(recentDocuments);
        }
    }
}