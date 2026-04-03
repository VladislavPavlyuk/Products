using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Products.Data;

public sealed class ProductsContextFactory : IDesignTimeDbContextFactory<ProductsContext>
{
    public ProductsContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ProductsContext>();
        optionsBuilder.UseSqlServer(
            "Server=(localdb)\\mssqllocaldb;Database=ProductsDb_Migrations;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true");
        return new ProductsContext(optionsBuilder.Options);
    }
}
