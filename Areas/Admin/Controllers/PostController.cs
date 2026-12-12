using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NewBiz.Areas.Admin.Filters;
using NewBiz.Areas.Admin.Models;
using NewBiz.Models;
using PagedList.Core;

namespace NewBiz.Areas.Admin.Controllers
{
    [Area("Admin")]
    [AdminAuthorize]
    public class PostController : Controller
    {
        private readonly DataContext _context;

        public PostController(DataContext context)
        {
            _context = context;
        }

        private List<SelectListItem> GetMenuSelectList(int? selectedId = null)
        {
            var items = new List<SelectListItem>
            {
                new SelectListItem { Text = "-- Chọn chuyên mục --", Value = "" }
            };

            var menus = _context.tblMenu
                .AsNoTracking()
                .Where(m => m.IsActive == true)
                .OrderBy(m => m.MenuOrder)
                .Select(m => new SelectListItem
                {
                    Text = m.MenuName,
                    Value = m.MenuID.ToString(),
                    Selected = selectedId.HasValue && m.MenuID == selectedId.Value
                })
                .ToList();

            items.AddRange(menus);
            return items;
        }

        public IActionResult Index(int page = 1)
        {
            var posts = _context.AdminPosts
                .AsNoTracking()
                .OrderByDescending(p => p.PostID);

            int pageSize = 10;
            PagedList<tblPost1> model = new PagedList<tblPost1>(posts, page, pageSize);
            return View(model);
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewBag.mnList = GetMenuSelectList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(tblPost1 post)
        {
            if (ModelState.IsValid)
            {
                post.CreatedDate = DateTime.Now;
                if (string.IsNullOrWhiteSpace(post.Author))
                {
                    post.Author = HttpContext.Session.GetString("AdminName") ?? "Quản trị viên";
                }

                _context.AdminPosts.Add(post);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewBag.mnList = GetMenuSelectList(post.MenuID);
            return View(post);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null) return NotFound();

            var post = await _context.AdminPosts.FindAsync(id);
            if (post == null) return NotFound();

            ViewBag.mnList = GetMenuSelectList(post.MenuID);
            return View(post);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, tblPost1 post)
        {
            if (id != post.PostID) return NotFound();

            if (ModelState.IsValid)
            {
                _context.AdminPosts.Update(post);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewBag.mnList = GetMenuSelectList(post.MenuID);
            return View(post);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(long id)
        {
            var post = await _context.AdminPosts.FindAsync(id);
            if (post != null)
            {
                _context.AdminPosts.Remove(post);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}