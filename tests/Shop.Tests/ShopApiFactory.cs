using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Shop.Api.Data;
using Shop.Api.Modules.Catalog;
using Shop.Api.Modules.Inventory;

namespace Shop.Tests;

public class ShopApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const decimal ProductPrice = 99.50m;

    private const int MaxTestConnections = 20;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddUserSecrets<Program>()
            .AddEnvironmentVariables()
            .Build();

        string? connectionString = configuration.GetConnectionString("ShopTest");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'ShopTest' is missing.");
        }

        // PostgreSQL chỉ nhận 100 kết nối. Nếu không giới hạn, test đồng thời mở
        // gần hết số đó và làm các test khác lỗi vì không kết nối được.
        var connection = new NpgsqlConnectionStringBuilder(connectionString)
        {
            MaxPoolSize = MaxTestConnections
        };

        builder.UseSetting("ConnectionStrings:Shop", connection.ConnectionString);
    }

    public async Task InitializeAsync()
    {
        using IServiceScope scope = Services.CreateScope();
        ShopDbContext dbContext = scope.ServiceProvider.GetRequiredService<ShopDbContext>();

        await dbContext.Database.MigrateAsync();
    }

    // Mỗi test tạo sản phẩm riêng nên không ảnh hưởng lẫn nhau.
    public async Task<long> CreateProductAsync(int stock)
    {
        using IServiceScope scope = Services.CreateScope();
        ShopDbContext dbContext = scope.ServiceProvider.GetRequiredService<ShopDbContext>();

        var item = new InventoryItem
        {
            Product = new Product { Name = "Test product", Price = ProductPrice },
            InitialQuantity = stock,
            AvailableQuantity = stock
        };
        dbContext.Inventory.Add(item);
        await dbContext.SaveChangesAsync();

        return item.ProductId;
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
    }
}
