using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Shop.Tests;

public class StartupTests
{
    [Fact]
    public void Startup_WhenStrategyIsUnknown_Throws()
    {
        using var baseFactory = new WebApplicationFactory<Program>();
        using WebApplicationFactory<Program> factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Shop", "Host=unused");
            builder.UseSetting("Orders:Strategy", "DoesNotExist");
        });

        var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("DoesNotExist", exception.Message);
    }
}
