using Shop.Api.Modules.Catalog;

namespace Shop.Api.Modules.Inventory;

public class InventoryItem
{
    public long ProductId { get; set; }

    public Product Product { get; set; } = null!;

    // Không đổi sau khi tạo, dùng để đối chiếu dữ liệu sau khi chạy tải.
    public int InitialQuantity { get; set; }

    public int AvailableQuantity { get; set; }
}
