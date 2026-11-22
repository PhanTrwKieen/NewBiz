using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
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
            var listMenus = _context.tblMenu
                .Where(m => m.IsActive == true && m.ParentID == 1)
                .OrderBy(m => m.MenuOrder)
                .ToList();
            return View("Default", listMenus);
        }
    }
}