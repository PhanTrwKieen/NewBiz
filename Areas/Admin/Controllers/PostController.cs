using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using NewBiz.Areas.Admin.Models;
using NewBiz.Models;
using NewBiz.Utilities;
using PagedList.Core;

namespace NewBiz.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class PostController : Controller
    {
        private readonly DataContext _context;

        public PostController(DataContext context)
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

        private List<SelectListItem> GetMenuSelectList()
        {
            var mnList = (from m in _context.tblAdminMenu
                          select new SelectListItem
                          {
                              Text = m.ItemName,
                              Value = m.AdminMenuID.ToString()
                          }).ToList();

            mnList.Insert(0, new SelectListItem { Text = "--- Chọn Chuyên Mục ---", Value = "0" });
            return mnList;
        }

        [HttpGet]
        [Route("/Admin/Post")]
        [Route("/Admin/Post/Index")]
        [Route("/Admin/post-index{page:int}.html", Name = "PostIndex")]
        public IActionResult Index(int page = 1)
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            var posts = _context.Posts.OrderByDescending(p => p.PostID);
            int pageSize = 10;
            PagedList<tblPost> model = new PagedList<tblPost>(posts, page, pageSize);
            return View(model);
        }

        [HttpGet]
        public IActionResult Create()
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            ViewBag.mnList = GetMenuSelectList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(tblPost post)
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            if (ModelState.IsValid)
            {
                post.CreatedDate = DateTime.Now;
                _context.Posts.Add(post);
                _context.SaveChanges();
                return RedirectToAction(nameof(Index));
            }

            ViewBag.mnList = GetMenuSelectList();
            return View(post);
        }

        [HttpGet]
        public IActionResult Edit(long id)
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            var post = _context.Posts.Find(id);
            if (post == null)
            {
                return NotFound();
            }

            ViewBag.mnList = GetMenuSelectList();
            return View(post);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(long id, tblPost post)
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            if (id != post.PostID)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(post);
                    _context.SaveChanges();
                }
                catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException)
                {
                    if (!_context.Posts.Any(e => e.PostID == post.PostID))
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

            ViewBag.mnList = GetMenuSelectList();
            return View(post);
        }

        [HttpGet]
        public IActionResult Delete(long id)
        {
            var guard = EnsureLoggedIn();
            if (guard != null) return guard;

            var post = _context.Posts.Find(id);
            if (post != null)
            {
                _context.Posts.Remove(post);
                _context.SaveChanges();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}