using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Products.Models;

namespace Products.Data
{
    public class ProductsContext : DbContext
    {
        public ProductsContext(DbContextOptions<ProductsContext> options)
            : base(options)
        {
        }

        public DbSet<Product> Product { get; set; } = default!;

        /// <summary>
        /// Ensures database is created and seeds 20 Product entities if the table is empty.
        /// Uses EF Core execution strategy to handle transient failures.
        /// </summary>
        public static async Task InitializeAsync(IServiceProvider services, ILogger? logger = null)
        {
            // Create a scope to get a context instance
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ProductsContext>();

            try
            {
                // Ensure database exists (creates DB if not present)
                await context.Database.EnsureCreatedAsync();

                // If any products exist, nothing to do
                if (await context.Product.AnyAsync())
                {
                    return;
                }

                // Use the execution strategy to perform operations that may need retries
                var strategy = context.Database.CreateExecutionStrategy();

                await strategy.ExecuteAsync(async () =>
                {
                    // For relational providers, use a transaction for the seeding operation
                    if (context.Database.IsRelational())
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
                    }
                    else
                    {
                        var products = Enumerable.Range(1, 20).Select(i => new Product
                        {
                            Name = $"Sample Product {i}",
                            Price = Math.Round(10m + (decimal)(i * 1.5m), 2),
                            Description = $"Auto-seeded product #{i}"
                        }).ToList();

                        await context.Product.AddRangeAsync(products);
                        await context.SaveChangesAsync();
                    }
                });
            }
            catch (Exception ex)
            {
                logger?.LogError(ex, "ProductsContext initialization failed.");
                // Rethrow so caller can decide; caller (Program.cs) will catch and log without crashing the app.
                throw;
            }
        }
    }
}
