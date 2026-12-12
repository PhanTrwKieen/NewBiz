using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewBiz.Areas.Admin.Filters;
using NewBiz.Models;

namespace NewBiz.Controllers;

public class HomeController : Controller
{
    private readonly DataContext _context;
    private readonly IWebHostEnvironment _env;

    private static readonly HashSet<string> AllowedDocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".ppt", ".pptx", ".xls", ".xlsx", ".zip", ".rar"
    };

    private const long MaxDocumentFileSize = 50L * 1024 * 1024; // 50 MB

    public HomeController(DataContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    public async Task<IActionResult> Index()
    {
        var documents = await _context.Documents
            .Include(d => d.Category)
            .AsNoTracking()
            .OrderByDescending(d => d.Id)
            .ToListAsync();

        ViewBag.TotalDocuments = documents.Count;
        ViewBag.TotalDownloads = documents.Sum(d => d.DownloadCount);
        ViewBag.TotalCategories = await _context.Categories.CountAsync(c => c.IsActive == true);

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
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendContact(string name, string email, string subject, string message)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(message))
        {
            TempData["ErrorMsg"] = "Vui lòng điền đầy đủ các thông tin bắt buộc.";
            TempData["ErrorMessage"] = TempData["ErrorMsg"];
            return RedirectToAction(nameof(Contact));
        }

        string cleanEmail = email.Trim();
        bool isBlocked = await _context.tblContacts.AnyAsync(c => c.Email == cleanEmail && c.IsBlocked == true);
        if (isBlocked)
        {
            TempData["ErrorMsg"] = "Địa chỉ email này đã bị hạn chế gửi phản hồi trên hệ thống.";
            TempData["ErrorMessage"] = TempData["ErrorMsg"];
            return RedirectToAction(nameof(Contact));
        }

        var contact = new tblContact
        {
            Name = name.Trim(),
            Email = cleanEmail,
            Subject = string.IsNullOrWhiteSpace(subject) ? "Yêu cầu hỗ trợ tài liệu" : subject.Trim(),
            Message = message.Trim(),
            CreatedDate = DateTime.Now,
            IsRead = false,
            IsBlocked = false
        };

        _context.tblContacts.Add(contact);
        await _context.SaveChangesAsync();

        TempData["SuccessMsg"] = "Gửi phản hồi thành công! Cảm ơn bạn đã đóng góp ý kiến cho hệ thống VinhUni Docs.";
        TempData["SuccessMessage"] = TempData["SuccessMsg"];
        return RedirectToAction(nameof(Contact));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Contact(tblContact model)
    {
        if (ModelState.IsValid && !string.IsNullOrWhiteSpace(model.Email))
        {
            string cleanEmail = model.Email.Trim();
            bool isBlocked = await _context.tblContacts.AnyAsync(c => c.Email == cleanEmail && c.IsBlocked == true);
            if (isBlocked)
            {
                TempData["ErrorMessage"] = "Địa chỉ email này đã bị hạn chế gửi phản hồi trên hệ thống.";
                TempData["ErrorMsg"] = TempData["ErrorMessage"];
                return View(model);
            }

            model.Name = model.Name?.Trim() ?? string.Empty;
            model.Email = cleanEmail;
            model.Subject = string.IsNullOrWhiteSpace(model.Subject) ? "Yêu cầu hỗ trợ tài liệu" : model.Subject.Trim();
            model.Message = model.Message?.Trim() ?? string.Empty;
            model.CreatedDate = DateTime.Now;
            model.IsRead = false;
            model.IsBlocked = false;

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
        ViewBag.Categories = await _context.Categories
            .AsNoTracking()
            .Where(c => c.IsActive == true)
            .OrderBy(c => c.Order ?? 0)
            .ThenBy(c => c.CategoryName)
            .ToListAsync();

        var documents = await _context.Documents
            .Include(d => d.Category)
            .AsNoTracking()
            .OrderByDescending(d => d.Id)
            .ToListAsync();

        return View(documents);
    }

    // 2. Xử lý nhận file tài liệu do sinh viên đóng góp và lưu vào SQL Server
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("/Share/Create")]
    public async Task<IActionResult> ShareDocument(string title, string? description, string? sharedBy, int? categoryId, IFormFile? fileUpload)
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

        int validCategoryId = 0;
        if (categoryId.HasValue && await _context.Categories.AnyAsync(c => c.CategoryID == categoryId.Value))
        {
            validCategoryId = categoryId.Value;
        }
        else
        {
            validCategoryId = await _context.Categories
                .Where(c => c.IsActive == true)
                .OrderBy(c => c.Order ?? 0)
                .Select(c => c.CategoryID)
                .FirstOrDefaultAsync();
        }

        if (validCategoryId == 0)
        {
            TempData["ErrorMessage"] = "Hệ thống chưa có danh mục học phần nào khả dụng. Vui lòng thử lại sau.";
            return RedirectToAction(nameof(Share));
        }

        string uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "documents");
        if (!Directory.Exists(uploadsFolder))
        {
            Directory.CreateDirectory(uploadsFolder);
        }

        string uniqueFileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        string filePath = Path.Combine(uploadsFolder, uniqueFileName);

        await using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await fileUpload.CopyToAsync(stream);
        }

        string sessionUser = HttpContext.Session.GetString("AdminName") ?? string.Empty;
        string authorName = !string.IsNullOrWhiteSpace(sharedBy)
            ? sharedBy.Trim()
            : (!string.IsNullOrWhiteSpace(sessionUser) ? sessionUser : "Sinh viên VinhUni");

        var document = new Document
        {
            Title = title.Trim(),
            Description = description?.Trim(),
            FilePath = "/uploads/documents/" + uniqueFileName,
            FileUrl = "/uploads/documents/" + uniqueFileName,
            SharedBy = authorName,
            DownloadCount = 0,
            CategoryId = validCategoryId,
            CreatedDate = DateTime.Now
        };

        _context.Documents.Add(document);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Chia sẻ tài liệu thành công lên hệ thống!";
        return RedirectToAction(nameof(Share));
    }

    [Route("/document-details/{id}")]
    public IActionResult Details(int? id)
    {
        if (id == null) return NotFound();
        return RedirectToAction("Details", "Document", new { id });
    }

    // Trang thông báo lỗi đồng bộ nhận diện thương hiệu (403, 404, 500)
    [Route("/Home/StatusCode")]
    public IActionResult StatusCode(int code = 404)
    {
        ViewBag.StatusCode = code;
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    // Bảo vệ route /Admin/Dashboard bằng AdminAuthorize
    [AdminAuthorize]
    [Route("/Admin/Dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        ViewBag.TotalDocuments = await _context.Documents.CountAsync();
        ViewBag.TotalDownloads = await _context.Documents.SumAsync(d => (int?)d.DownloadCount) ?? 0;
        ViewBag.TotalContacts = await _context.tblContacts.CountAsync();
        ViewBag.TotalBookmarks = await _context.DocumentBookmarks.CountAsync();
        ViewBag.TotalReviews = await _context.DocumentReviews.CountAsync();

        var topDocuments = await _context.Documents
            .Include(d => d.Category)
            .AsNoTracking()
            .OrderByDescending(d => d.DownloadCount)
            .Take(5)
            .ToListAsync();

        return View("~/Views/Home/Dashboard.cshtml", topDocuments);
    }
}