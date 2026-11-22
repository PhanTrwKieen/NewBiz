using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NewBiz.Areas.Admin.Models
{
    [Table("tblPost1")] // Ánh xạ đúng tên bảng SQL Server
    public class tblPost1
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)] // Khóa chính tự tăng
        public long PostID { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tiêu đề bài viết")]
        public string? Title { get; set; }

        public string? Abstract { get; set; }
        public string? Contents { get; set; }
        public string? Images { get; set; }
        public string? Link { get; set; }
        public string? Author { get; set; }
        public DateTime? CreatedDate { get; set; }
        public bool IsActive { get; set; } // Kiểu bool chuẩn giúp tránh lỗi Checkbox
        public int PostOrder { get; set; }
        public int MenuID { get; set; }
    }
}