using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NewBiz.Models
{
    [Table("tblPost1")]
    public class tblPost
    {
        [Key]
        public long PostID { get; set; }        // Khớp bigint
        public string? Title { get; set; }        // Khớp nvarchar(4000)
        public string? Abstract { get; set; }     // Khớp nvarchar(4000)
        public string? Contents { get; set; }     // Khớp ntext
        public string? Images { get; set; }       // Khớp nvarchar(4000)
        public string? Link { get; set; }         // Khớp nvarchar(4000)

        [Column("Authour")]                       // Ánh xạ đúng tên cột 'Authour' có chữ 'u' trong SQL
        public string? Author { get; set; }

        public int? MenuID { get; set; }          // Khớp int
        public bool? IsActive { get; set; }       // Khớp bit
        public int? PostOrder { get; set; }       // Khớp int
        public DateTime? CreatedDate { get; set; }// Khớp datetime
    }
}