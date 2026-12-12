using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NewBiz.Areas.Admin.Models
{
    [Table("tblPost1")]
    public class tblPost1
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public long PostID { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tiêu đề bài viết")]
        public string? Title { get; set; }

        public string? Abstract { get; set; }
        public string? Contents { get; set; }
        public string? Images { get; set; }
        public string? Link { get; set; }

        [Column("Authour")]
        public string? Author { get; set; }

        public DateTime? CreatedDate { get; set; }
        public bool IsActive { get; set; }
        public int PostOrder { get; set; }
        public int MenuID { get; set; }
    }
}