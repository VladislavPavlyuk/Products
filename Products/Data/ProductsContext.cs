using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Products.Models;

namespace Products.Data;

public class ProductsContext : DbContext
{
    public ProductsContext(DbContextOptions<ProductsContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Product { get; set; } = default!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>()
            .Property(p => p.Price)
            .HasPrecision(18, 2);
    }

    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ProductsContext>();

        var strategy = context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(() => context.Database.MigrateAsync());

        if (await context.Product.AnyAsync())
            return;

        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await context.Database.BeginTransactionAsync();
            var products = Enumerable.Range(1, 20).Select(i => new Product
            {
                Name = $"Sample Product {i}",
                Price = Math.Round(10m + (decimal)(i * 1.5m), 2),
                Description = $"Auto-seeded product #{i}"
            }).ToList();

            await context.Product.AddRangeAsync(products);
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        });
    }
}
