using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewBiz.Models;
using System.Text;
using System.Text.Json;

namespace NewBiz.Controllers
{
    public class DocumentInteractionController : Controller
    {
        private readonly DataContext _context;
        private readonly IConfiguration _configuration;

        public DocumentInteractionController(DataContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        private string? GetCurrentUserName()
        {
            var sessionUser = HttpContext.Session.GetString("AdminName");
            if (!string.IsNullOrWhiteSpace(sessionUser)) return sessionUser.Trim();

            if (User?.Identity?.IsAuthenticated == true && !string.IsNullOrWhiteSpace(User.Identity.Name))
                return User.Identity.Name.Trim();

            return null;
        }

        private bool IsCurrentUserAdmin()
        {
            var role = HttpContext.Session.GetString("AdminRole");
            return string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase) || User.IsInRole("Admin");
        }

        // ==================== 1. LẤY TRẠNG THÁI TƯƠNG TÁC CỦA TÀI LIỆU ====================
        [HttpGet]
        public async Task<IActionResult> GetSummary(int documentId)
        {
            var userName = GetCurrentUserName();
            bool isAdmin = IsCurrentUserAdmin();

            var reviews = await _context.DocumentReviews
                .AsNoTracking()
                .Where(r => r.DocumentID == documentId)
                .OrderByDescending(r => r.CreatedDate)
                .ToListAsync();

            bool isBookmarked = !string.IsNullOrEmpty(userName) && await _context.DocumentBookmarks
                .AsNoTracking()
                .AnyAsync(b => b.DocumentID == documentId && b.UserName == userName);

            double avgRating = reviews.Any() ? Math.Round(reviews.Average(r => r.Rating), 1) : 0;

            return Json(new
            {
                success = true,
                isLoggedIn = !string.IsNullOrEmpty(userName),
                currentUser = userName ?? string.Empty,
                isAdmin,
                isBookmarked,
                averageRating = avgRating,
                totalReviews = reviews.Count,
                reviews = reviews.Select(r => new
                {
                    r.ReviewID,
                    r.UserName,
                    r.Rating,
                    comment = r.Comment ?? string.Empty,
                    createdDate = r.CreatedDate.ToString("dd/MM/yyyy HH:mm"),
                    canDelete = isAdmin || (!string.IsNullOrEmpty(userName) && string.Equals(r.UserName, userName, StringComparison.OrdinalIgnoreCase))
                })
            });
        }

        // ==================== 2. LƯU / BỎ LƯU TÀI LIỆU (BOOKMARK) ====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleBookmark(int documentId, string? title, string? category)
        {
            var userName = GetCurrentUserName();
            if (string.IsNullOrEmpty(userName))
            {
                return Json(new
                {
                    success = false,
                    requireLogin = true,
                    message = "Vui lòng đăng nhập tài khoản để lưu tài liệu vào tủ sách cá nhân."
                });
            }

            var existing = await _context.DocumentBookmarks
                .FirstOrDefaultAsync(b => b.DocumentID == documentId && b.UserName == userName);

            bool bookmarked;
            if (existing != null)
            {
                _context.DocumentBookmarks.Remove(existing);
                bookmarked = false;
            }
            else
            {
                string finalTitle = title?.Trim() ?? string.Empty;
                string finalCategory = category?.Trim() ?? string.Empty;

                if (string.IsNullOrWhiteSpace(finalTitle) || string.IsNullOrWhiteSpace(finalCategory))
                {
                    var docInfo = await _context.Documents
                        .Include(d => d.Category)
                        .AsNoTracking()
                        .FirstOrDefaultAsync(d => d.Id == documentId);

                    if (docInfo != null)
                    {
                        if (string.IsNullOrWhiteSpace(finalTitle)) finalTitle = docInfo.Title;
                        if (string.IsNullOrWhiteSpace(finalCategory)) finalCategory = docInfo.Category?.CategoryName ?? "Học liệu chuyên ngành";
                    }
                }

                _context.DocumentBookmarks.Add(new tblDocumentBookmark
                {
                    DocumentID = documentId,
                    DocumentTitle = string.IsNullOrWhiteSpace(finalTitle) ? $"Tài liệu #{documentId}" : finalTitle,
                    CategoryName = string.IsNullOrWhiteSpace(finalCategory) ? "Học liệu chuyên ngành" : finalCategory,
                    UserName = userName,
                    CreatedDate = DateTime.Now
                });
                bookmarked = true;
            }

            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                isBookmarked = bookmarked,
                message = bookmarked ? "Đã lưu tài liệu vào danh sách cá nhân." : "Đã bỏ lưu tài liệu."
            });
        }

        // ==================== 3. GỬI ĐÁNH GIÁ SAO & BÌNH LUẬN HỌC THUẬT ====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitReview(int documentId, int rating, string? comment)
        {
            var userName = GetCurrentUserName();
            if (string.IsNullOrEmpty(userName))
            {
                return Json(new
                {
                    success = false,
                    requireLogin = true,
                    message = "Bạn cần đăng nhập để đánh giá và thảo luận về tài liệu này."
                });
            }

            rating = Math.Clamp(rating, 1, 5);
            var cleanComment = (comment ?? string.Empty).Trim();
            if (cleanComment.Length > 1000)
                cleanComment = cleanComment.Substring(0, 1000);

            var existing = await _context.DocumentReviews
                .FirstOrDefaultAsync(r => r.DocumentID == documentId && r.UserName == userName);

            if (existing != null)
            {
                existing.Rating = rating;
                existing.Comment = cleanComment;
                existing.CreatedDate = DateTime.Now;
            }
            else
            {
                _context.DocumentReviews.Add(new tblDocumentReview
                {
                    DocumentID = documentId,
                    UserName = userName,
                    Rating = rating,
                    Comment = cleanComment,
                    CreatedDate = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();
            return await GetSummary(documentId);
        }

        // ==================== 4. XÓA ĐÁNH GIÁ (CHÍNH CHỦ HOẶC ADMIN) ====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteReview(int reviewId)
        {
            var userName = GetCurrentUserName();
            if (string.IsNullOrEmpty(userName))
            {
                return Json(new { success = false, requireLogin = true, message = "Vui lòng đăng nhập để thực hiện thao tác này." });
            }

            var review = await _context.DocumentReviews.FindAsync(reviewId);
            if (review == null)
            {
                return Json(new { success = false, message = "Không tìm thấy đánh giá cần xóa." });
            }

            bool isOwner = string.Equals(review.UserName, userName, StringComparison.OrdinalIgnoreCase);
            if (!isOwner && !IsCurrentUserAdmin())
            {
                return Json(new { success = false, message = "Bạn không có quyền xóa đánh giá của người dùng khác." });
            }

            int docId = review.DocumentID;
            _context.DocumentReviews.Remove(review);
            await _context.SaveChangesAsync();

            return await GetSummary(docId);
        }

        // ==================== 5. TRỢ LÝ AI TÓM TẮT & TẠO CÂU HỎI ÔN TẬP ====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AiStudyAssistant(string? title, string? category, string? description, string mode = "summary", int? documentId = null)
        {
            string docTitle = title?.Trim() ?? string.Empty;
            string docCat = category?.Trim() ?? string.Empty;
            string docDesc = description?.Trim() ?? string.Empty;

            if (documentId.HasValue && documentId.Value > 0 && (string.IsNullOrWhiteSpace(docTitle) || string.IsNullOrWhiteSpace(docDesc)))
            {
                var dbDoc = await _context.Documents
                    .Include(d => d.Category)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(d => d.Id == documentId.Value);

                if (dbDoc != null)
                {
                    if (string.IsNullOrWhiteSpace(docTitle)) docTitle = dbDoc.Title;
                    if (string.IsNullOrWhiteSpace(docCat)) docCat = dbDoc.Category?.CategoryName ?? string.Empty;
                    if (string.IsNullOrWhiteSpace(docDesc)) docDesc = dbDoc.Description ?? string.Empty;
                }
            }

            if (string.IsNullOrWhiteSpace(docTitle)) docTitle = "Tài liệu học tập CNTT";
            if (string.IsNullOrWhiteSpace(docCat)) docCat = "Công nghệ thông tin";
            if (string.IsNullOrWhiteSpace(docDesc))
                docDesc = "Tài liệu tổng hợp kiến thức nền tảng, ví dụ thực hành và bài tập vận dụng theo chuẩn chương trình đào tạo đại học.";

            var ollamaUrl = _configuration["AiAssistant:OllamaUrl"];
            var ollamaModel = _configuration["AiAssistant:Model"] ?? "qwen2.5:7b";

            if (!string.IsNullOrWhiteSpace(ollamaUrl))
            {
                try
                {
                    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
                    string prompt = mode switch
                    {
                        "quiz" => $"Hãy tạo 3 câu hỏi trắc nghiệm ôn tập ngắn gọn (có đáp án đúng) bằng tiếng Việt cho tài liệu '{docTitle}' thuộc học phần '{docCat}'. Nội dung mô tả: {docDesc}",
                        "roadmap" => $"Hãy gợi ý lộ trình 3 bước ôn tập hiệu quả và 5 từ khóa trọng tâm bằng tiếng Việt cho tài liệu '{docTitle}' ({docCat}).",
                        _ => $"Hãy tóm tắt 3 ý cốt lõi nhất bằng tiếng Việt (dạng gạch đầu dòng ngắn gọn) cho tài liệu '{docTitle}' thuộc môn '{docCat}'. Mô tả: {docDesc}"
                    };

                    var payload = JsonSerializer.Serialize(new { model = ollamaModel, prompt, stream = false });
                    var response = await http.PostAsync(ollamaUrl, new StringContent(payload, Encoding.UTF8, "application/json"));
                    if (response.IsSuccessStatusCode)
                    {
                        var json = await response.Content.ReadAsStringAsync();
                        using var doc = JsonDocument.Parse(json);
                        if (doc.RootElement.TryGetProperty("response", out var aiText))
                        {
                            return Json(new { success = true, source = "AI Model", content = aiText.GetString() });
                        }
                    }
                }
                catch
                {
                    // Tự động chuyển sang bộ phân tích chuẩn hóa nếu dịch vụ AI ngoài chưa bật
                }
            }

            string generatedContent = mode switch
            {
                "quiz" =>
                    $"BỘ CÂU HỎI ÔN TẬP NHANH — {docTitle.ToUpper()}\n\n" +
                    $"Câu 1: Mục tiêu trọng tâm của tài liệu \"{docTitle}\" trong học phần {docCat} là gì?\n" +
                    $"   A. Chỉ giới thiệu lịch sử hình thành\n" +
                    $"   B. Hệ thống hóa lý thuyết cốt lõi, quy trình triển khai và bài tập vận dụng thực tế (Đáp án đúng)\n" +
                    $"   C. Tài liệu tham khảo ngoài chuyên ngành\n\n" +
                    $"Câu 2: Khi ôn tập nhóm học liệu thuộc chủ đề {docCat}, sinh viên nên ưu tiên thực hiện bước nào trước?\n" +
                    $"   A. Nắm vững khái niệm nền tảng và cấu trúc bài toán trước khi làm đề mẫu (Đáp án đúng)\n" +
                    $"   B. Học thuộc lòng mã nguồn mà không chạy thử\n" +
                    $"   C. Bỏ qua phần tổng kết chương\n\n" +
                    $"Câu 3: Giá trị thực tiễn cao nhất khi áp dụng nội dung \"{docTitle}\" vào đồ án môn học là gì?\n" +
                    $"   A. Chuẩn hóa thiết kế, giảm lỗi logic và tối ưu hiệu năng hệ thống (Đáp án đúng)\n" +
                    $"   B. Chỉ dùng để trang trí báo cáo",

                "roadmap" =>
                    $"LỘ TRÌNH ÔN TẬP ĐỀ XUẤT — {docTitle}\n\n" +
                    $"• Bước 1 (Đọc lướt cấu trúc - 15 phút): Xem mục lục, nắm các khái niệm chính của học phần {docCat}.\n" +
                    $"• Bước 2 (Thực hành trọng tâm - 45 phút): Đối chiếu phần mô tả ({docDesc}) với bài tập mẫu hoặc ví dụ minh họa.\n" +
                    $"• Bước 3 (Tự kiểm tra - 20 phút): Tự giải lại các câu hỏi cuối chương và lưu tài liệu vào Tủ sách để tra cứu nhanh trước kỳ thi.\n\n" +
                    $"Từ khóa trọng tâm: #{docCat.Replace(" ", "")} #GiaoTrinhChuan #OnThiVinhUni #TaiLieuHocTap",

                _ =>
                    $"TÓM TẮT NỘI DUNG CHÍNH — {docTitle}\n\n" +
                    $"• Phạm vi học phần: Thuộc nhóm kiến thức chuyên ngành {docCat}, phù hợp cho sinh viên ôn tập giữa kỳ, cuối kỳ và làm đồ án môn học.\n" +
                    $"• Điểm cốt lõi: {docDesc}\n" +
                    $"• Khuyến nghị sử dụng: Nên kết hợp đọc slide lý thuyết song song với việc làm bài tập thực hành để nắm chắc kiến thức."
            };

            return Json(new
            {
                success = true,
                source = "VinhUni Smart Study",
                content = generatedContent
            });
        }

        // ==================== 6. TRANG TỦ TÀI LIỆU ĐÃ LƯU CỦA SINH VIÊN ====================
        [HttpGet]
        public async Task<IActionResult> MyBookmarks()
        {
            var userName = GetCurrentUserName();
            if (string.IsNullOrEmpty(userName))
            {
                return RedirectToAction("Index", "Login", new { area = "Admin", returnUrl = "/DocumentInteraction/MyBookmarks" });
            }

            var items = await _context.DocumentBookmarks
                .AsNoTracking()
                .Where(b => b.UserName == userName)
                .OrderByDescending(b => b.CreatedDate)
                .ToListAsync();

            ViewBag.CurrentUserName = userName;
            return View(items);
        }
    }
}