using Design_proj.Models;
using Microsoft.EntityFrameworkCore;


namespace Design_proj.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>().ToTable("orders");
        modelBuilder.Entity<Item>().ToTable("items");
        modelBuilder.Entity<OrderItem>().ToTable("order_items");
        modelBuilder.Entity<User>().ToTable("users");

        modelBuilder.Entity<Order>()
            .Property(o => o.CreatedAt)
            .HasDefaultValueSql("CURRENT_TIMESTAMP");
        
        modelBuilder.Entity<Order>()
            .Property(o => o.Status)
            .HasConversion<string>()
            .HasMaxLength(20);
        
        modelBuilder.Entity<Order>()
            .Property(o => o.Priority)
            .HasConversion<string>()
            .HasMaxLength(10);
        
        modelBuilder.Entity<Order>()
            .HasOne(o => o.Picker)
            .WithMany()
            .HasForeignKey(o => o.PickerId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<OrderItem>()
            .HasKey(oi => new { oi.ExternalOrderId, oi.ItemId });

        modelBuilder.Entity<OrderItem>()
            .HasOne(oi => oi.Order)
            .WithMany(o => o.OrderItems)
            .HasForeignKey(oi => oi.ExternalOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<OrderItem>()
            .HasOne(oi => oi.Item)
            .WithMany(i => i.ItemOrders)
            .HasForeignKey(oi => oi.ItemId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<OrderItem>()
            .HasIndex(oi => new { oi.ExternalOrderId, oi.ItemId })
            .IsUnique();
        
        modelBuilder.Entity<User>().Property(u => u.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("CURRENT_TIMESTAMP");

        modelBuilder.Entity<User>().Property(u => u.Role).HasConversion<string>().HasMaxLength(20);

        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
    }
}
