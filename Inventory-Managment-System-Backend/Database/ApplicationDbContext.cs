using Inventory_Managment_System_Backend.Model;
using Inventory_Managment_System_Backend.Model.Inventory_Managment_System_Backend.Model;
using Microsoft.EntityFrameworkCore;

namespace Inventory_Managment_System_Backend.Database
{
    public class ApplicationDbContext : DbContext
    {

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }


        // entity category && db table name 

        public DbSet<Category> Categories { get; set; }

        public DbSet<Product> Products { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            
            // extra rules regarding the tables for category
            modelBuilder.Entity<Category>(entity =>
            {
                entity.Property(c => c.CategoryName).IsRequired().HasMaxLength(60);
                entity.Property(c => c.Description).HasMaxLength(250);
                entity.HasIndex(c => c.CategoryName).IsUnique();
            });


            // Product configuration
            modelBuilder.Entity<Product>(entity =>
            {
                entity.Property(p => p.ProductCode).IsRequired().HasMaxLength(30);
                entity.Property(p => p.ProductName).IsRequired().HasMaxLength(100);
                entity.Property(p => p.Description).HasMaxLength(250);
                entity.Property(p => p.UnitPrice).HasPrecision(11, 2);
                entity.HasIndex(p => p.ProductCode).IsUnique();

                entity.HasOne(p => p.Category)
                      .WithMany(c => c.Products)
                      .HasForeignKey(p => p.CategoryId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

        }

    }
}
