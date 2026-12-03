namespace Shop.Api.Modules.Orders;

public record OrderResponse(
    Guid Id, long ProductId, int Quantity, decimal UnitPrice, DateTimeOffset CreatedAt);
