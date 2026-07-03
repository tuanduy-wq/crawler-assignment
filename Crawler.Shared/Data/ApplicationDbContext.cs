using Crawler.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace Crawler.Shared.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Article> Articles { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // Ngăn chặn trùng lặp URL tại tầng Database
        modelBuilder.Entity<Article>().HasIndex(a => a.Url).IsUnique();
    }
}