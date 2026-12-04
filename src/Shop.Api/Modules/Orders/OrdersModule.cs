using Shop.Api.Modules.Orders.Strategies;

namespace Shop.Api.Modules.Orders;

public static class OrdersModule
{
    private const string StrategyKey = "Orders:Strategy";

    public static IServiceCollection AddOrders(
        this IServiceCollection services, IConfiguration configuration)
    {
        string? strategy = configuration[StrategyKey];

        switch (strategy)
        {
            case "Naive":
                services.AddScoped<IPlaceOrderStrategy, NaivePlaceOrderStrategy>();
                break;
            default:
                // Dừng ngay, vì chạy nhầm cách xử lý sẽ làm kết quả đo bị gán sai.
                throw new InvalidOperationException($"Unknown {StrategyKey}: '{strategy}'.");
        }

        return services;
    }
}
