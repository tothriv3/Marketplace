using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Data;

/// <summary>
/// Контекст БД. Схема создаётся SQL-скриптом (Database/01_schema.sql),
/// здесь только описание соответствия классов и таблиц.
/// </summary>
public class MarketplaceDbContext : DbContext
{
    public MarketplaceDbContext(DbContextOptions<MarketplaceDbContext> options) : base(options) { }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<PickupPoint> PickupPoints => Set<PickupPoint>();
    public DbSet<OrderStatus> OrderStatuses => Set<OrderStatus>();
    public DbSet<DeliveryMethod> DeliveryMethods => Set<DeliveryMethod>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Справочники с фиксированными Id (не IDENTITY)
        b.Entity<Role>(e =>
        {
            e.ToTable("Roles");
            e.Property(x => x.Id).ValueGeneratedNever();
        });
        b.Entity<OrderStatus>(e =>
        {
            e.ToTable("OrderStatuses");
            e.Property(x => x.Id).ValueGeneratedNever();
        });
        b.Entity<DeliveryMethod>(e =>
        {
            e.ToTable("DeliveryMethods");
            e.Property(x => x.Id).ValueGeneratedNever();
        });

        b.Entity<User>(e =>
        {
            e.ToTable("Users");
            e.HasIndex(x => x.Login).IsUnique();
            e.HasOne(x => x.Role).WithMany(r => r.Users).HasForeignKey(x => x.RoleId);
        });

        b.Entity<Category>(e => e.ToTable("Categories"));

        b.Entity<Product>(e =>
        {
            e.ToTable("Products");
            e.Property(x => x.Price).HasPrecision(10, 2);
            e.HasOne(x => x.Category).WithMany(c => c.Products).HasForeignKey(x => x.CategoryId);
        });

        b.Entity<CartItem>(e =>
        {
            e.ToTable("CartItems");
            e.HasKey(x => new { x.UserId, x.ProductId });
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        });

        b.Entity<Favorite>(e =>
        {
            e.ToTable("Favorites");
            e.HasKey(x => new { x.UserId, x.ProductId });
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        });

        b.Entity<Review>(e =>
        {
            e.ToTable("Reviews");
            e.HasOne(x => x.Product).WithMany(p => p.Reviews).HasForeignKey(x => x.ProductId);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        b.Entity<PickupPoint>(e => e.ToTable("PickupPoints"));

        b.Entity<Order>(e =>
        {
            e.ToTable("Orders");
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
            e.HasOne(x => x.Status).WithMany().HasForeignKey(x => x.StatusId);
            e.HasOne(x => x.DeliveryMethod).WithMany().HasForeignKey(x => x.DeliveryMethodId);
            e.HasOne(x => x.PickupPoint).WithMany().HasForeignKey(x => x.PickupPointId);
        });

        b.Entity<OrderItem>(e =>
        {
            e.ToTable("OrderItems");
            e.HasKey(x => new { x.OrderId, x.ProductId });
            e.Property(x => x.UnitPrice).HasPrecision(10, 2);
            e.HasOne(x => x.Order).WithMany(o => o.Items).HasForeignKey(x => x.OrderId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        });
    }
}
