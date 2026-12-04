using Microsoft.EntityFrameworkCore;
using Shop.Api.Data;
using Shop.Api.Modules.Inventory;

namespace Shop.Api.Modules.Orders.Strategies;

// Bản gốc có lỗi cố ý của kịch bản 01-flash-sale. Không sửa class này.
public class NaivePlaceOrderStrategy : IPlaceOrderStrategy
{
    private readonly ShopDbContext _dbContext;

    public NaivePlaceOrderStrategy(ShopDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PlaceOrderResult> PlaceOrderAsync(
        long productId, int quantity, CancellationToken cancellationToken)
    {
        InventoryItem? item = await _dbContext.Inventory
            .Include(item => item.Product)
            .FirstOrDefaultAsync(item => item.ProductId == productId, cancellationToken);

        if (item is null)
        {
            return new PlaceOrderResult(PlaceOrderStatus.ProductNotFound);
        }

        if (item.AvailableQuantity < quantity)
        {
            return new PlaceOrderResult(PlaceOrderStatus.OutOfStock);
        }

        item.AvailableQuantity -= quantity;

        var order = new Order
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            Quantity = quantity,
            UnitPrice = item.Product.Price,
            CreatedAt = DateTimeOffset.UtcNow
        };
        _dbContext.Orders.Add(order);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new PlaceOrderResult(PlaceOrderStatus.Success, order);
    }
}
