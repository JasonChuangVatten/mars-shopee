using MarsShopee.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace MarsShopee.Infrastructure.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users { get; set; } = null!;
    public DbSet<Product> Products { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User Entity Configuration (T013)
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Username)
                .IsRequired()
                .HasMaxLength(50);

            entity.HasIndex(e => e.Username)
                .IsUnique();

            entity.Property(e => e.PasswordHash)
                .IsRequired()
                .HasMaxLength(256);

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            // Seed data: mars 帳號
            // 使用固定的密碼雜湊和時間戳，避免每次產生新的 migration
            entity.HasData(new User
            {
                Id = 1,
                Username = "mars",
                PasswordHash = "$2a$11$J6Sfa89sIJSJO9qf4fORzOIuR1oqCZIjESE9AVEruMPx6JaEkFmyS", // !QAZ2wsx
                CreatedAt = new DateTime(2025, 12, 18, 8, 0, 0, DateTimeKind.Utc)
            });
        });

        // Product Entity Configuration (T014)
        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(200);

            entity.HasIndex(e => e.Name);

            entity.Property(e => e.Description)
                .HasMaxLength(2000);

            entity.Property(e => e.Stock)
                .IsRequired();

            entity.Property(e => e.Price)
                .IsRequired()
                .HasPrecision(18, 2);

            entity.Property(e => e.ImagePath)
                .HasMaxLength(500);

            entity.Property(e => e.StorageLocation)
                .HasMaxLength(500);

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            entity.Property(e => e.LastSoldPrice)
                .HasPrecision(18, 2);

            // Check Constraints
            entity.ToTable(t => t.HasCheckConstraint("CK_Products_Stock", "[Stock] >= 0"));
            entity.ToTable(t => t.HasCheckConstraint("CK_Products_Price", "[Price] > 0"));
            entity.ToTable(t => t.HasCheckConstraint("CK_Products_SoldQuantity", "[SoldQuantity] IS NULL OR [SoldQuantity] >= 0"));
            entity.ToTable(t => t.HasCheckConstraint("CK_Products_LastSoldPrice", "[LastSoldPrice] IS NULL OR [LastSoldPrice] > 0"));
        });
    }
}
