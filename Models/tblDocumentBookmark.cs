using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NewBiz.Models
{
    [Table("tblDocumentBookmark")]
    public class tblDocumentBookmark
    {
        [Key]
        public int BookmarkID { get; set; }

        [Required]
        public int DocumentID { get; set; }

        [StringLength(255)]
        public string? DocumentTitle { get; set; }

        [StringLength(150)]
        public string? CategoryName { get; set; }

        [Required]
        [StringLength(100)]
        public string UserName { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }
}