using ProductDiscovery.Persistence.Repositories;

namespace ProductDiscovery.McpServer.Tools;

public static class ProductCatalogTools
{
    public static void MapEndpoints(WebApplication app)
    {
        var group = app.MapGroup("/mcp/product-catalog").WithTags("Product Catalog MCP");

        group.MapPost("/products/batch", async (GetProductsRequest request, ProductRepository repo) =>
        {
            var products = await repo.GetByIdsAsync(request.ProductIds);
            return Results.Ok(products);
        });

        group.MapGet("/products/{productId}", async (string productId, string category, ProductRepository repo) =>
        {
            var product = await repo.GetAsync(productId, category);
            return product is null ? Results.NotFound() : Results.Ok(product);
        });

        group.MapGet("/products/{productId}/attributes", async (string productId, string category,
            ProductRepository repo) =>
        {
            var product = await repo.GetAsync(productId, category);
            if (product is null) return Results.NotFound();
            return Results.Ok(new { product.ProductId, product.Attributes, product.Tags, product.Category });
        });

        group.MapPost("/products/availability", async (GetProductsRequest request, ProductRepository repo) =>
        {
            var products = await repo.GetByIdsAsync(request.ProductIds);
            var availability = products.Select(p => new
            {
                p.ProductId,
                p.Availability,
                p.Shipping
            });
            return Results.Ok(availability);
        });

        group.MapGet("/products/category/{category}/schema", (string category) =>
        {
            var schemas = new Dictionary<string, object>
            {
                ["laptops"] = new { attributes = new[] { "screenSize", "weightLbs", "batteryHours", "processor", "ram", "storage" } },
                ["tablets"] = new { attributes = new[] { "screenSize", "weightLbs", "batteryHours", "storageGB", "hasPen" } },
                ["headphones"] = new { attributes = new[] { "type", "noiseCancelling", "wireless", "batteryHours" } },
                ["monitors"] = new { attributes = new[] { "screenSize", "resolution", "panelType", "refreshRate" } }
            };

            return schemas.TryGetValue(category, out var schema) ? Results.Ok(schema) : Results.NotFound();
        });

        group.MapGet("/products/{productId}/related", async (string productId, int? limit,
            ProductRepository repo) =>
        {
            var product = await repo.GetByIdsAsync([productId]);
            if (product.Count == 0) return Results.NotFound();

            var related = await repo.SearchAsync(category: product[0].Category, top: limit ?? 5);
            return Results.Ok(related.Where(p => p.ProductId != productId));
        });
    }

    public record GetProductsRequest(List<string> ProductIds);
}
