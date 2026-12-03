namespace Shop.Tests;

// Dùng chung một API cho mọi test, để migration chỉ chạy một lần.
[CollectionDefinition(Name)]
public class ShopApiCollection : ICollectionFixture<ShopApiFactory>
{
    public const string Name = "Shop API";
}
