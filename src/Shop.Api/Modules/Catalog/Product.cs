namespace Shop.Api.Modules.Catalog;

public class Product
{
    public long Id { get; set; }

    public required string Name { get; set; }

    public decimal Price { get; set; }
}
