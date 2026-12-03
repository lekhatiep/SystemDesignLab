using Microsoft.EntityFrameworkCore;
using Shop.Api.Data;
using Shop.Api.Modules.Inventory;

namespace Shop.Api.Modules.Catalog;

public static class ProductEndpoints
{
    public static void MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/products/{id:long}", GetProductAsync);
    }

    private static async Task<IResult> GetProductAsync(
        long id,
        ShopDbContext dbContext,
        CancellationToken cancellationToken)
    {
        InventoryItem? item = await dbContext.Inventory
            .AsNoTracking()
            .Include(item => item.Product)
            .FirstOrDefaultAsync(item => item.ProductId == id, cancellationToken);

        if (item is null)
        {
            return ApiErrors.Create(
                StatusCodes.Status404NotFound, ApiErrors.ProductNotFound, "Product not found.");
        }

        var response = new ProductResponse(
            item.ProductId, item.Product.Name, item.Product.Price, item.AvailableQuantity);

        return Results.Ok(response);
    }
}
