namespace Shop.Api.Modules.Catalog;

public record ProductResponse(long Id, string Name, decimal Price, int AvailableQuantity);
