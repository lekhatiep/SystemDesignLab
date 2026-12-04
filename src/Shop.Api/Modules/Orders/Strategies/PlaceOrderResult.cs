namespace Shop.Api.Modules.Orders.Strategies;

// Order chỉ có giá trị khi Status là Success.
public record PlaceOrderResult(PlaceOrderStatus Status, Order? Order = null);
