using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Products;
using Products.Controllers;
using Products.Data;

var builder = WebApplication.CreateBuilder(args);

var keyVaultUri = builder.Configuration["KeyVault:AzureUri"]
    ?? builder.Configuration["ConnectionStrings:AzureUri"];
if (!string.IsNullOrWhiteSpace(keyVaultUri))
    builder.Configuration.AddAzureKeyVault(new Uri(keyVaultUri), new Azure.Identity.DefaultAzureCredential());

const string missingProductsContext =
    "Missing connection string 'ProductsContext'. Use Azure Connection strings, env ConnectionStrings__ProductsContext, or Key Vault secret ConnectionStrings--ProductsContext.";

builder.Services.AddDbContext<ProductsContext>((sp, options) =>
{
    var cs = sp.GetRequiredService<IConfiguration>().GetConnectionString("ProductsContext")
        ?? throw new InvalidOperationException(missingProductsContext);
    options.UseSqlServer(cs, sql => sql.EnableRetryOnFailure());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddAuthorization();

var app = builder.Build();

app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex)
    {
        var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Unhandled exception");
        if (context.Response.HasStarted)
            throw;

        var env = context.RequestServices.GetRequiredService<IWebHostEnvironment>();
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/problem+json; charset=utf-8";
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Title = "Server error",
            Detail = ApiErrorDetail.Format(ex, env),
            Status = StatusCodes.Status500InternalServerError,
        });
    }
});

var onAzure = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBSITE_SITE_NAME"));
if (app.Environment.IsDevelopment()
    || app.Configuration.GetValue("EnableSwagger", false)
    || onAzure)
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapProductEndpoints();

try
{
    await ProductsContext.InitializeAsync(app.Services);
    app.Logger.LogInformation("Database migrated and seed completed.");
}
catch (Exception ex)
{
    app.Logger.LogError(ex, "Database initialization failed; API may be degraded.");
}

app.Run();
