using Microsoft.AspNetCore.Mvc;
using NewBiz.Models;

namespace NewBiz.Areas.Admin.Components
{
    [ViewComponent(Name = "AdminMenu")]
    public class AdminMenuComponent : ViewComponent
    {
        private readonly DataContext _context;

        public AdminMenuComponent(DataContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var menuList = _context.tblAdminMenu.Where(m => m.IsActive == true).OrderBy(m => m.ItemOrder).ToList();
            return await Task.FromResult((IViewComponentResult)View("Default", menuList));
        }
    }
}