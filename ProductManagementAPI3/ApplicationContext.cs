using Microsoft.EntityFrameworkCore;
using Product_Management_API3.Features.Products; 

namespace Product_Management_API3; 

public class ApplicationContext : DbContext
{
    public DbSet<Product> Products { get; private set; }

    public ApplicationContext(DbContextOptions<ApplicationContext> options)
        : base(options)
    {
        Products = Set<Product>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        modelBuilder.Entity<Product>()
            .HasIndex(p => p.SKU)
            .IsUnique();
        
        modelBuilder.Entity<Product>()
            .HasIndex(p => new { p.Name, p.Brand })
            .IsUnique();
    }
}