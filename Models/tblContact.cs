using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NewBiz.Models
{
    [Table("tblContact")]
    public class tblContact
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ContactID { get; set; }

        public string? Name { get; set; }

        public string? Email { get; set; }

        public string? Subject { get; set; }

        public string? Message { get; set; }

        public DateTime? CreatedDate { get; set; } = DateTime.Now;

        public bool IsRead { get; set; } = false;

        public bool? IsBlocked { get; set; } = false;
    }
}