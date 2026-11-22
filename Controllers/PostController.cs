using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewBiz.Models;

namespace NewBiz.Controllers
{
    public class PostController : Controller
    {
        private readonly DataContext _context;

        public PostController(DataContext context)
        {
            _context = context;
        }

        // Action xử lý khi người dùng bấm xem chi tiết tài liệu
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var post = await _context.Posts.FirstOrDefaultAsync(m => m.PostID == id);
            
            if (post == null)
            {
                return NotFound();
            }

            return View(post);
        }
    }
}