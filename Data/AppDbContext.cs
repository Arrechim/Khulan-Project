using Microsoft.EntityFrameworkCore;
using KhulanProject.Models;

namespace KhulanProject.Data;

public class AppDbContext : DbContext
{
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<CheckUp> CheckUps => Set<CheckUp>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        options.UseSqlite("Data Source=khulan.db");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Client>()
            .HasMany(c => c.CheckUps)
            .WithOne(cu => cu.Client)
            .HasForeignKey(cu => cu.ClientId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Client>()
            .Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(200);

        modelBuilder.Entity<CheckUp>()
            .Property(cu => cu.WeightKg)
            .IsRequired();
    }
}
