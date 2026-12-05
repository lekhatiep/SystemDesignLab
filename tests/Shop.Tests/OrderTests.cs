using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shop.Api.Data;
using Shop.Api.Modules.Catalog;
using Shop.Api.Modules.Inventory;
using Shop.Api.Modules.Orders;

namespace Shop.Tests;

[Collection(ShopApiCollection.Name)]
public class OrderTests
{
    private const long UnknownProductId = long.MaxValue;

    private readonly ShopApiFactory _factory;
    private readonly HttpClient _client;

    public OrderTests(ShopApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PlaceOrder_WhenStockIsEnough_CreatesOrderAndReducesStock()
    {
        long productId = await _factory.CreateProductAsync(stock: 10);

        HttpResponseMessage response = await PlaceOrderAsync(productId, quantity: 3);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        OrderResponse? created = await response.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.NotNull(created);
        Assert.Equal(productId, created.ProductId);
        Assert.Equal(3, created.Quantity);
        Assert.Equal(ShopApiFactory.ProductPrice, created.UnitPrice);

        OrderResponse? saved = await _client.GetFromJsonAsync<OrderResponse>(response.Headers.Location);
        Assert.NotNull(saved);
        Assert.Equal(created.Id, saved.Id);

        ProductResponse? product = await _client.GetFromJsonAsync<ProductResponse>($"/api/products/{productId}");
        Assert.NotNull(product);
        Assert.Equal(7, product.AvailableQuantity);
    }

    [Fact]
    public async Task PlaceOrder_WhenSoldOutSequentially_RejectsExtraOrdersAndKeepsDataConsistent()
    {
        const int stock = 3;
        const int attempts = 5;
        long productId = await _factory.CreateProductAsync(stock);

        int successCount = 0;
        for (int i = 0; i < attempts; i++)
        {
            HttpResponseMessage response = await PlaceOrderAsync(productId, quantity: 1);
            if (response.StatusCode == HttpStatusCode.Created)
            {
                successCount++;
            }
            else
            {
                await AssertErrorAsync(response, HttpStatusCode.Conflict, "OUT_OF_STOCK");
            }
        }

        Assert.Equal(stock, successCount);
        await AssertDataIsConsistentAsync(productId);
    }

    // Bản gốc (Naive) được phép trượt test này. Các cách sửa phải đạt.
    [Fact]
    [Trait("Category", "Concurrency")]
    public async Task PlaceOrder_WhenManyRequestsArriveTogether_KeepsDataConsistent()
    {
        const int stock = 20;
        const int requestCount = 200;
        long productId = await _factory.CreateProductAsync(stock);

        var requests = new List<Task<HttpResponseMessage>>();
        for (int i = 0; i < requestCount; i++)
        {
            requests.Add(PlaceOrderAsync(productId, quantity: 1));
        }

        await Task.WhenAll(requests);

        await AssertDataIsConsistentAsync(productId);
    }

    [Fact]
    public async Task PlaceOrder_WhenQuantityExceedsStock_ReturnsOutOfStockAndKeepsStock()
    {
        long productId = await _factory.CreateProductAsync(stock: 2);

        HttpResponseMessage response = await PlaceOrderAsync(productId, quantity: 3);

        await AssertErrorAsync(response, HttpStatusCode.Conflict, "OUT_OF_STOCK");
        ProductResponse? product = await _client.GetFromJsonAsync<ProductResponse>($"/api/products/{productId}");
        Assert.NotNull(product);
        Assert.Equal(2, product.AvailableQuantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task PlaceOrder_WhenQuantityIsNotPositive_ReturnsInvalidRequest(int quantity)
    {
        long productId = await _factory.CreateProductAsync(stock: 10);

        HttpResponseMessage response = await PlaceOrderAsync(productId, quantity);

        await AssertErrorAsync(response, HttpStatusCode.BadRequest, "INVALID_REQUEST");
    }

    [Fact]
    public async Task PlaceOrder_WhenJsonIsMalformed_ReturnsInvalidRequest()
    {
        var content = new StringContent("{ \"productId\": ", Encoding.UTF8, "application/json");

        HttpResponseMessage response = await _client.PostAsync("/api/orders", content);

        await AssertErrorAsync(response, HttpStatusCode.BadRequest, "INVALID_REQUEST");
    }

    [Fact]
    public async Task PlaceOrder_WhenProductDoesNotExist_ReturnsProductNotFound()
    {
        HttpResponseMessage response = await PlaceOrderAsync(UnknownProductId, quantity: 1);

        await AssertErrorAsync(response, HttpStatusCode.NotFound, "PRODUCT_NOT_FOUND");
    }

    [Fact]
    public async Task GetOrder_WhenOrderDoesNotExist_ReturnsOrderNotFound()
    {
        HttpResponseMessage response = await _client.GetAsync($"/api/orders/{Guid.NewGuid()}");

        await AssertErrorAsync(response, HttpStatusCode.NotFound, "ORDER_NOT_FOUND");
    }

    [Fact]
    public async Task GetProduct_WhenProductDoesNotExist_ReturnsProductNotFound()
    {
        HttpResponseMessage response = await _client.GetAsync($"/api/products/{UnknownProductId}");

        await AssertErrorAsync(response, HttpStatusCode.NotFound, "PRODUCT_NOT_FOUND");
    }

    private Task<HttpResponseMessage> PlaceOrderAsync(long productId, int quantity)
    {
        return _client.PostAsJsonAsync("/api/orders", new PlaceOrderRequest(productId, quantity));
    }

    private static async Task AssertErrorAsync(
        HttpResponseMessage response, HttpStatusCode expectedStatus, string expectedCode)
    {
        Assert.Equal(expectedStatus, response.StatusCode);

        JsonElement body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(expectedCode, body.GetProperty("code").GetString());
    }

    // Ba điều kiện trong docs/architecture.md, mục "Điều kiện luôn phải đúng".
    private async Task AssertDataIsConsistentAsync(long productId)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        ShopDbContext dbContext = scope.ServiceProvider.GetRequiredService<ShopDbContext>();

        InventoryItem item = await dbContext.Inventory
            .AsNoTracking()
            .SingleAsync(item => item.ProductId == productId);
        int orderedQuantity = await dbContext.Orders
            .Where(order => order.ProductId == productId)
            .SumAsync(order => order.Quantity);

        Assert.True(item.AvailableQuantity >= 0);
        Assert.True(orderedQuantity <= item.InitialQuantity);
        Assert.Equal(item.InitialQuantity, item.AvailableQuantity + orderedQuantity);
    }
}
