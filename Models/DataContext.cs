using Microsoft.EntityFrameworkCore;
using NewBiz.Areas.Admin.Models;

namespace NewBiz.Models
{
    public class DataContext : DbContext
    {
        public DataContext(DbContextOptions<DataContext> options) : base(options)
        {
        }

        public DbSet<tblMenu> tblMenu { get; set; }
        public DbSet<AdminUser> AdminUsers { get; set; }
        public DbSet<tblPost1> AdminPosts { get; set; }
        public DbSet<Document> Documents { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<tblContact> tblContacts { get; set; }
        public DbSet<AdminMenu> tblAdminMenu { get; set; }
        public DbSet<tblDocumentReview> DocumentReviews { get; set; }
        public DbSet<tblDocumentBookmark> DocumentBookmarks { get; set; }
    }
}