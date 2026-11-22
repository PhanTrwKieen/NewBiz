using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewBiz.Models;
using NewBiz.Utilities;

namespace NewBiz.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ContactController : Controller
    {
        private readonly DataContext _context;

        public ContactController(DataContext context)
        {
            _context = context;
        }

        // 1. Hiển thị danh sách các phản hồi của sinh viên
        public async Task<IActionResult> Index()
        {
            if (!Functions.IsLogin())
            {
                return RedirectToAction("Index", "Login");
            }

            var contacts = await _context.tblContacts.OrderByDescending(c => c.CreatedDate).ToListAsync();
            return View(contacts);
        }

        // 2. Xem chi tiết phản hồi và tự động chuyển IsRead thành true (Đã đọc)
        public async Task<IActionResult> Details(int id)
        {
            if (!Functions.IsLogin())
            {
                return RedirectToAction("Index", "Login");
            }

            var contact = await _context.tblContacts.FindAsync(id);
            if (contact == null)
            {
                return NotFound();
            }

            // Nếu tin nhắn đang ở trạng thái chưa đọc -> Chuyển thành đã đọc
            if (contact.IsRead == false)
            {
                contact.IsRead = true;
                _context.Update(contact);
                await _context.SaveChangesAsync();
            }

            return View(contact);
        }

        // 3. Xóa phản hồi
        public async Task<IActionResult> Delete(int id)
        {
            if (!Functions.IsLogin())
            {
                return RedirectToAction("Index", "Login");
            }

            var contact = await _context.tblContacts.FindAsync(id);
            if (contact != null)
            {
                _context.tblContacts.Remove(contact);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
        // 4. Chặn người dùng / phản hồi
public async Task<IActionResult> Block(int id)
{
    if (!Functions.IsLogin())
    {
        return RedirectToAction("Index", "Login");
    }

    var contact = await _context.tblContacts.FindAsync(id);
    if (contact != null)
    {
        // Bạn có thể xử lý xóa phản hồi hoặc cập nhật cột trạng thái IsActive / IsBlocked nếu DB có cột này
        _context.tblContacts.Remove(contact);
        await _context.SaveChangesAsync();
    }
    return RedirectToAction(nameof(Index));
}
    }
}