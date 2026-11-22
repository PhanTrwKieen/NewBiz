using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NewBiz.Models;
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
        public DbSet<tblPost> Posts { get; set; }
        public DbSet<Document> Documents { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<tblContact> tblContacts { get; set; }
        public DbSet<NewBiz.Areas.Admin.Models.AdminMenu> tblAdminMenu { get; set; }
    }
}