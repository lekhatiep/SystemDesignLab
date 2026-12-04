using Microsoft.EntityFrameworkCore;
using Shop.Api;
using Shop.Api.Data;
using Shop.Api.Modules.Catalog;
using Shop.Api.Modules.Orders;

var builder = WebApplication.CreateBuilder(args);

string? connectionString = builder.Configuration.GetConnectionString("Shop");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Connection string 'Shop' is missing.");
}

builder.Services.AddDbContext<ShopDbContext>(options =>
{
    options.UseNpgsql(connectionString);
    options.UseSnakeCaseNamingConvention();
});

builder.Services.AddHealthChecks().AddDbContextCheck<ShopDbContext>();
builder.Services.AddApiErrors();
builder.Services.AddOrders(builder.Configuration);

var app = builder.Build();

if (args.Contains("migrate"))
{
    using IServiceScope scope = app.Services.CreateScope();
    ShopDbContext dbContext = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
    await dbContext.Database.MigrateAsync();
    return;
}

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapHealthChecks("/health");
app.MapProductEndpoints();
app.MapOrderEndpoints();

app.Run();

// WebApplicationFactory trong Shop.Tests cần class Program ở mức public.
public partial class Program
{
}
