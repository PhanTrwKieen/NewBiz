using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewBiz.Areas.Admin.Filters;
using NewBiz.Models;

namespace NewBiz.Areas.Admin.Controllers
{
    [Area("Admin")]
    [AdminAuthorize]
    public class ContactController : Controller
    {
        private readonly DataContext _context;

        public ContactController(DataContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var contacts = await _context.tblContacts.OrderByDescending(c => c.CreatedDate).ToListAsync();
            return View(contacts);
        }

        public async Task<IActionResult> Details(int id)
        {
            var contact = await _context.tblContacts.FindAsync(id);
            if (contact == null) return NotFound();

            if (!contact.IsRead)
            {
                contact.IsRead = true;
                await _context.SaveChangesAsync();
            }

            return View(contact);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleRead(int id)
        {
            var contact = await _context.tblContacts.FindAsync(id);
            if (contact == null) return NotFound();

            contact.IsRead = !contact.IsRead;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Block(int id)
        {
            var contact = await _context.tblContacts.FindAsync(id);
            if (contact == null) return NotFound();

            contact.IsBlocked = !(contact.IsBlocked == true);
            contact.IsRead = true;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var contact = await _context.tblContacts.FindAsync(id);
            if (contact != null)
            {
                _context.tblContacts.Remove(contact);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}