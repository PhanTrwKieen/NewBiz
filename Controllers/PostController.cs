using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewBiz.Areas.Admin.Models;
using NewBiz.Models;
using NewBiz.Utilities;

namespace NewBiz.Controllers
{
    public class PostController : Controller
    {
        private readonly DataContext _context;

        public PostController(DataContext context)
        {
            _context = context;
        }

        // 1. Danh sách bài viết, thông báo học thuật & hướng dẫn (tìm kiếm + phân trang Server)
        public async Task<IActionResult> Index(string? searchString, int? page = 1)
        {
            ViewBag.CurrentSearch = searchString;

            var posts = _context.AdminPosts
                .AsNoTracking()
                .Where(p => p.IsActive == true)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                string keyword = searchString.Trim().ToLower();
                posts = posts.Where(p =>
                    (p.Title != null && p.Title.ToLower().Contains(keyword)) ||
                    (p.Abstract != null && p.Abstract.ToLower().Contains(keyword)) ||
                    (p.Author != null && p.Author.ToLower().Contains(keyword)));
            }

            posts = posts.OrderByDescending(p => p.CreatedDate).ThenByDescending(p => p.PostID);

            var pagedPosts = await PaginatedList<tblPost1>.CreateAsync(posts, page ?? 1, 9);
            return View(pagedPosts);
        }

        // 2. Xem chi tiết bài viết (chỉ hiển thị bài đang bật IsActive == true, trừ khi Admin xem trước)
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            bool isAdmin = string.Equals(HttpContext.Session.GetString("AdminRole"), "Admin", StringComparison.OrdinalIgnoreCase);

            var post = await _context.AdminPosts
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.PostID == id && (m.IsActive == true || isAdmin));

            if (post == null)
            {
                return NotFound();
            }

            ViewBag.RelatedPosts = await _context.AdminPosts
                .AsNoTracking()
                .Where(p => p.PostID != post.PostID && p.IsActive == true)
                .OrderByDescending(p => p.CreatedDate)
                .Take(4)
                .ToListAsync();

            return View(post);
        }
    }
}