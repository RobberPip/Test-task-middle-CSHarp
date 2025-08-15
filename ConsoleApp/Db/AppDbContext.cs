using ConsoleApp.Models;
using Microsoft.EntityFrameworkCore;

namespace ConsoleApp.Db;

public class AppDbContext : DbContext
{
    public DbSet<Dish> Dishes => Set<Dish>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Dish>().HasKey(d => d.Id);
    }
}
