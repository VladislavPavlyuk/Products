using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.EntityFrameworkCore;
using Products.Data;
using Products.Models;

namespace Products.Controllers;

public static class ProductEndpoints
{
    public static void MapProductEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/Product").WithTags(nameof(Product));

        group.MapGet("/", async (ProductsContext db) => await db.Product.ToListAsync())
            .WithName("GetAllProducts")
            .WithOpenApi();

        group.MapGet("/{id}", async Task<Results<Ok<Product>, NotFound>> (int id, ProductsContext db) =>
            await db.Product.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id) is { } model
                ? TypedResults.Ok(model)
                : TypedResults.NotFound())
            .WithName("GetProductById")
            .WithOpenApi();

        group.MapPut("/{id}", async Task<Results<Ok, NotFound>> (int id, Product product, ProductsContext db) =>
        {
            var affected = await db.Product
                .Where(p => p.Id == id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.Id, product.Id)
                    .SetProperty(p => p.Name, product.Name)
                    .SetProperty(p => p.Price, product.Price)
                    .SetProperty(p => p.Description, product.Description));
            return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
        })
            .WithName("UpdateProduct")
            .WithOpenApi();

        group.MapPost("/", async (Product product, ProductsContext db) =>
        {
            db.Product.Add(product);
            await db.SaveChangesAsync();
            return TypedResults.Created($"/api/Product/{product.Id}", product);
        })
            .WithName("CreateProduct")
            .WithOpenApi();

        group.MapDelete("/{id}", async Task<Results<Ok, NotFound>> (int id, ProductsContext db) =>
        {
            var affected = await db.Product.Where(p => p.Id == id).ExecuteDeleteAsync();
            return affected == 1 ? TypedResults.Ok() : TypedResults.NotFound();
        })
            .WithName("DeleteProduct")
            .WithOpenApi();
    }
}
