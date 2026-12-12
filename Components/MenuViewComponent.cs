using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewBiz.Models;

namespace NewBiz.Components
{
    [ViewComponent(Name = "MenuView")]
    public class MenuViewComponent : ViewComponent
    {
        private readonly DataContext _context;

        public MenuViewComponent(DataContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var listMenus = await _context.tblMenu
                .AsNoTracking()
                .Where(m => m.IsActive == true && m.ParentID == 1)
                .OrderBy(m => m.MenuOrder)
                .ToListAsync();

            return View("Default", listMenus);
        }
    }
}