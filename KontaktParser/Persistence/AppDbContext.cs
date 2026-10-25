using KontaktParser.Models;
using Microsoft.EntityFrameworkCore;

namespace KontaktParser.Persistance;

public class AppDbContext : DbContext
{
    public DbSet<Product> Products => Set<Product>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Product>()
            .HasIndex(p => p.ProductUrl)
            .IsUnique();
    }
}
