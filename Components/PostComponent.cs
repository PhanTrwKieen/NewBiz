using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewBiz.Models;

namespace NewBiz.Components
{
    [ViewComponent(Name = "PostView")]
    public class PostComponent : ViewComponent
    {
        private readonly DataContext _context;

        public PostComponent(DataContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var listPosts = await _context.AdminPosts
                .AsNoTracking()
                .Where(p => p.IsActive == true)
                .OrderByDescending(p => p.CreatedDate)
                .Take(6)
                .ToListAsync();

            return View("Default", listPosts);
        }
    }
}