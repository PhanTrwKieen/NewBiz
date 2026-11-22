using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewBiz.Models;

namespace NewBiz.Controllers;

public class HomeController : Controller
{
    private readonly DataContext _context;

    private static readonly HashSet<string> AllowedDocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".ppt", ".pptx", ".xls", ".xlsx", ".zip", ".rar"
    };

    private const long MaxDocumentFileSize = 50L * 1024 * 1024; // 50 MB

    public HomeController(DataContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var documents = await _context.Documents
            .AsNoTracking()
            .OrderByDescending(d => d.Id)
            .ToListAsync();

        return View(documents);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    public IActionResult About()
    {
        return View();
    }

    [HttpGet]
    public IActionResult Contact()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> SendContact(string name, string email, string subject, string message)
    {
        if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(message))
        {
            var contact = new tblContact
            {
                Name = name.Trim(),
                Email = email.Trim(),
                Subject = string.IsNullOrWhiteSpace(subject) ? "Yêu cầu hỗ trợ tài liệu" : subject.Trim(),
                Message = message.Trim(),
                CreatedDate = DateTime.Now,
                IsRead = false
            };

            _context.tblContacts.Add(contact);
            await _context.SaveChangesAsync();

            TempData["SuccessMsg"] = "Gửi phản hồi thành công! Cảm ơn bạn đã đóng góp ý kiến cho hệ thống VinhUni Docs.";
            TempData["SuccessMessage"] = TempData["SuccessMsg"];
        }
        else
        {
            TempData["ErrorMsg"] = "Vui lòng điền đầy đủ các thông tin bắt buộc.";
            TempData["ErrorMessage"] = TempData["ErrorMsg"];
        }

        return RedirectToAction(nameof(Contact));
    }

    [HttpPost]
    public async Task<IActionResult> Contact(tblContact model)
    {
        if (ModelState.IsValid)
        {
            model.Name = model.Name?.Trim() ?? string.Empty;
            model.Email = model.Email?.Trim() ?? string.Empty;
            model.Subject = string.IsNullOrWhiteSpace(model.Subject) ? "Yêu cầu hỗ trợ tài liệu" : model.Subject.Trim();
            model.Message = model.Message?.Trim() ?? string.Empty;
            model.CreatedDate = DateTime.Now;
            model.IsRead = false;

            _context.tblContacts.Add(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Gửi phản hồi thành công! Cảm ơn bạn đã đóng góp ý kiến.";
            TempData["SuccessMsg"] = TempData["SuccessMessage"];
            return RedirectToAction(nameof(Contact));
        }

        TempData["ErrorMessage"] = "Vui lòng kiểm tra lại thông tin liên hệ.";
        TempData["ErrorMsg"] = TempData["ErrorMessage"];
        return View(model);
    }

    // 1. Hiển thị trang Chia sẻ tài liệu (/Share)
    [Route("/Share")]
    public async Task<IActionResult> Share()
    {
        var documents = await _context.Documents
            .AsNoTracking()
            .OrderByDescending(d => d.Id)
            .ToListAsync();

        return View(documents);
    }

    // 2. Xử lý nhận file tài liệu do sinh viên đóng góp và lưu vào SQL Server
    [HttpPost]
    [Route("/Share/Create")]
    public async Task<IActionResult> ShareDocument(string title, string description, string sharedBy, IFormFile fileUpload)
    {
        if (string.IsNullOrWhiteSpace(title) || fileUpload == null || fileUpload.Length == 0)
        {
            TempData["ErrorMessage"] = "Vui lòng nhập tên tài liệu và chọn file đính kèm hợp lệ.";
            return RedirectToAction(nameof(Share));
        }

        if (fileUpload.Length > MaxDocumentFileSize)
        {
            TempData["ErrorMessage"] = "Dung lượng tệp vượt quá giới hạn cho phép (tối đa 50 MB).";
            return RedirectToAction(nameof(Share));
        }

        string extension = Path.GetExtension(fileUpload.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedDocumentExtensions.Contains(extension))
        {
            TempData["ErrorMessage"] = "Định dạng tệp không được hỗ trợ. Chỉ chấp nhận PDF, DOC/DOCX, PPT/PPTX, XLS/XLSX, ZIP, RAR.";
            return RedirectToAction(nameof(Share));
        }

        string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
        if (!Directory.Exists(uploadsFolder))
        {
            Directory.CreateDirectory(uploadsFolder);
        }

        string safeOriginalName = Path.GetFileName(fileUpload.FileName);
        string uniqueFileName = $"{Guid.NewGuid()}_{safeOriginalName}";
        string filePath = Path.Combine(uploadsFolder, uniqueFileName);

        await using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await fileUpload.CopyToAsync(stream);
        }

        var document = new NewBiz.Models.Document
        {
            Title = title.Trim(),
            Description = description?.Trim(),
            FilePath = "/uploads/" + uniqueFileName,
            SharedBy = string.IsNullOrWhiteSpace(sharedBy) ? "Sinh viên VinhUni" : sharedBy.Trim(),
            DownloadCount = 0,
            CategoryId = 1,
            CreatedDate = DateTime.Now
        };

        _context.Documents.Add(document);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Chia sẻ tài liệu thành công lên hệ thống!";
        return RedirectToAction(nameof(Share));
    }

    [Route("/document-details/{id}")]
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var document = await _context.Documents
            .Include(d => d.Category)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (document == null) return NotFound();

        return View(document);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    // Action hiển thị trang Thống kê cho Admin (/Admin/Dashboard)
    [Route("/Admin/Dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        ViewBag.TotalDocuments = await _context.Documents.CountAsync();
        ViewBag.TotalDownloads = await _context.Documents.SumAsync(d => (int?)d.DownloadCount) ?? 0;
        ViewBag.TotalContacts = await _context.tblContacts.CountAsync();

        var topDocuments = await _context.Documents
            .AsNoTracking()
            .OrderByDescending(d => d.DownloadCount)
            .Take(5)
            .ToListAsync();

        return View("~/Views/Home/Dashboard.cshtml", topDocuments);
    }
}