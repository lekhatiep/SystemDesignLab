using System.Net;

namespace Shop.Tests;

[Collection(ShopApiCollection.Name)]
public class HealthTests
{
    private readonly HttpClient _client;

    public HealthTests(ShopApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetHealth_WhenDatabaseIsReachable_ReturnsOk()
    {
        HttpResponseMessage response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
