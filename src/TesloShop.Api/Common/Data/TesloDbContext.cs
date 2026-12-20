namespace TesloShop.Api.Common.Data;

public class TesloDbContext(DbContextOptions<TesloDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.ToTable("users");
            e.Property(x => x.Email).HasMaxLength(450);
            e.HasIndex(x => x.Email).IsUnique();
        });

        b.Entity<Product>(e =>
        {
            e.ToTable("products");
            e.Property(x => x.Title).HasMaxLength(450);
            e.Property(x => x.Slug).HasMaxLength(450);
            e.Property(x => x.Gender).HasMaxLength(20);
            e.HasIndex(x => x.Title).IsUnique();
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasOne(x => x.User).WithMany(x => x.Products)
                .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
            e.HasMany(x => x.Images).WithOne(x => x.Product)
                .HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ProductImage>().ToTable("product_images");
    }
}
