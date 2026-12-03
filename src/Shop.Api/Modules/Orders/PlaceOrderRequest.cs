namespace Shop.Api.Modules.Orders;

public record PlaceOrderRequest(long ProductId, int Quantity);
