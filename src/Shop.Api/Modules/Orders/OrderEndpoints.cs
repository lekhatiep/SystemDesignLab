using Microsoft.EntityFrameworkCore;
using Shop.Api.Data;
using Shop.Api.Modules.Orders.Strategies;

namespace Shop.Api.Modules.Orders;

public static class OrderEndpoints
{
    public static void MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/orders", PlaceOrderAsync);
        app.MapGet("/api/orders/{id:guid}", GetOrderAsync);
    }

    private static async Task<IResult> PlaceOrderAsync(
        PlaceOrderRequest request,
        IPlaceOrderStrategy strategy,
        CancellationToken cancellationToken)
    {
        if (request.ProductId <= 0 || request.Quantity <= 0)
        {
            return ApiErrors.Create(
                StatusCodes.Status400BadRequest,
                ApiErrors.InvalidRequest,
                "productId and quantity must be greater than 0.");
        }

        PlaceOrderResult result = await strategy.PlaceOrderAsync(
            request.ProductId, request.Quantity, cancellationToken);

        switch (result.Status)
        {
            case PlaceOrderStatus.Success:
                OrderResponse response = ToResponse(result.Order!);
                return Results.Created($"/api/orders/{response.Id}", response);
            case PlaceOrderStatus.ProductNotFound:
                return ApiErrors.Create(
                    StatusCodes.Status404NotFound, ApiErrors.ProductNotFound, "Product not found.");
            case PlaceOrderStatus.OutOfStock:
                return ApiErrors.Create(
                    StatusCodes.Status409Conflict, ApiErrors.OutOfStock, "Not enough stock.");
            default:
                throw new InvalidOperationException($"Unhandled order status: {result.Status}.");
        }
    }

    private static async Task<IResult> GetOrderAsync(
        Guid id,
        ShopDbContext dbContext,
        CancellationToken cancellationToken)
    {
        Order? order = await dbContext.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

        if (order is null)
        {
            return ApiErrors.Create(
                StatusCodes.Status404NotFound, ApiErrors.OrderNotFound, "Order not found.");
        }

        return Results.Ok(ToResponse(order));
    }

    private static OrderResponse ToResponse(Order order)
    {
        return new OrderResponse(
            order.Id, order.ProductId, order.Quantity, order.UnitPrice, order.CreatedAt);
    }
}
