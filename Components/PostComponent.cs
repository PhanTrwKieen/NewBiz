using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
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
            // Lấy danh sách tài liệu mới nhất đang hoạt động
            var listPosts = _context.Posts
                .Where(p => p.IsActive == true)
                .OrderByDescending(p => p.CreatedDate)
                .Take(6) // Lấy 6 tài liệu mới nhất
                .ToList();
            
            return View("Default", listPosts);
        }
    }
}