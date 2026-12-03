namespace Shop.Api.Modules.Orders;

public class Order
{
    public Guid Id { get; set; }

    public long ProductId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
