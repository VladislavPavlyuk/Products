using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Products.Data;
using Products.Controllers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ProductsContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("ProductsContext") ?? throw new InvalidOperationException("Connection string 'ProductsContext' not found."),
        sqlOptions => sqlOptions.EnableRetryOnFailure() // enable transient retry on SQL Server
    ));

// Add services to the container.
builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.MapProductEndpoints();

// Attempt to initialize/seed the database but do not let failure crash the app.
// Log the error so you can inspect credentials/connection.
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();

    try
    {
        await ProductsContext.InitializeAsync(services, logger);
        logger.LogInformation("ProductsContext initialization/seeding completed.");
    }
    catch (Exception ex)
    {
        // Log and continue. Common causes: invalid connection string, auth issues, SQL server not available.
        logger.LogError(ex, "Database initialization failed. Application will continue without seeded data.");
    }
}

app.Run();
