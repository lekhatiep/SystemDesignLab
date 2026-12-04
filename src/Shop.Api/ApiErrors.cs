namespace Shop.Api;

public static class ApiErrors
{
    public const string InvalidRequest = "INVALID_REQUEST";
    public const string ProductNotFound = "PRODUCT_NOT_FOUND";
    public const string OrderNotFound = "ORDER_NOT_FOUND";
    public const string OutOfStock = "OUT_OF_STOCK";

    private const string CodeField = "code";

    public static IResult Create(int statusCode, string code, string title)
    {
        var extensions = new Dictionary<string, object?> { [CodeField] = code };

        return Results.Problem(statusCode: statusCode, title: title, extensions: extensions);
    }

    public static IServiceCollection AddApiErrors(this IServiceCollection services)
    {
        // Mặc định, JSON sai định dạng ném exception ở Development nhưng trả 400 ở Production.
        // Tắt đi để hai môi trường trả lỗi giống nhau.
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);

        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                // Lỗi 400 do framework tạo ra chưa có code.
                if (context.ProblemDetails.Status == StatusCodes.Status400BadRequest)
                {
                    context.ProblemDetails.Extensions.TryAdd(CodeField, InvalidRequest);
                }
            };
        });

        return services;
    }
}
