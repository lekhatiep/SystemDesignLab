namespace Shop.Api.Modules.Orders.Strategies;

public interface IPlaceOrderStrategy
{
    Task<PlaceOrderResult> PlaceOrderAsync(
        long productId, int quantity, CancellationToken cancellationToken);
}
