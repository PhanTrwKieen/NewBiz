using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NewBiz.Models
{
    [Table("tblDocument")]
    public class Document
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tiêu đề tài liệu")]
        [StringLength(200)]
        [Display(Name = "Tiêu đề tài liệu")]
        public string? Title { get; set; }

        [Display(Name = "Mô tả chi tiết")]
        public string? Description { get; set; }

        [Display(Name = "Danh mục")]
        public int CategoryId { get; set; }

        [ForeignKey(nameof(CategoryId))]
        public virtual Category? Category { get; set; }

        [Display(Name = "Đường dẫn File")]
        public string? FilePath { get; set; }

        [Display(Name = "URL File")]
        public string? FileUrl { get; set; }

        [Display(Name = "Lượt tải")]
        public int DownloadCount { get; set; }

        [Display(Name = "Ngày đăng")]
        public DateTime? CreatedDate { get; set; }

        [Display(Name = "Người chia sẻ")]
        public string? SharedBy { get; set; }
    }
}