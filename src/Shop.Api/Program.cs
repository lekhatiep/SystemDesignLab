var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();

var app = builder.Build();

app.MapHealthChecks("/health");

app.Run();

// WebApplicationFactory trong Shop.Tests cần class Program ở mức public.
public partial class Program
{
}
