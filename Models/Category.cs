using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NewBiz.Models
{
    [Table("tblCategory")]
    public class Category
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int CategoryID { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên danh mục")]
        public string? CategoryName { get; set; }

        public string? Description { get; set; }

        [Column("Order")]
        public int? Order { get; set; }

        public bool? IsActive { get; set; }
    }
}