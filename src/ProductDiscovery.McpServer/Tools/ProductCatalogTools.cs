using System.ComponentModel;
using ModelContextProtocol.Server;
using ProductDiscovery.Persistence.Repositories;

namespace ProductDiscovery.McpServer.Tools;

[McpServerToolType]
public sealed class ProductCatalogTools
{
    private readonly ProductRepository _repo;

    public ProductCatalogTools(ProductRepository repo)
    {
        _repo = repo;
    }

    [McpServerTool, Description("Get products by a batch of product IDs.")]
    public Task<List<ProductDiscovery.Contracts.Models.Product>> GetProductsByIdsAsync(
        [Description("The product IDs to retrieve.")] List<string> productIds)
    {
        return _repo.GetByIdsAsync(productIds);
    }

    [McpServerTool, Description("Get a single product by product ID and category.")]
    public Task<ProductDiscovery.Contracts.Models.Product?> GetProductAsync(
        [Description("The product ID.")] string productId,
        [Description("The product category partition key.")] string category)
    {
        return _repo.GetAsync(productId, category);
    }

    [McpServerTool, Description("Get attributes, tags, and category for a product.")]
    public async Task<object?> GetProductAttributesAsync(
        [Description("The product ID.")] string productId,
        [Description("The product category partition key.")] string category)
    {
        var product = await _repo.GetAsync(productId, category);
        return product is null ? null : new { product.ProductId, product.Attributes, product.Tags, product.Category };
    }

    [McpServerTool, Description("Get availability and shipping details for a list of products.")]
    public async Task<IEnumerable<object>> GetAvailabilityAsync(
        [Description("The product IDs to retrieve.")] List<string> productIds)
    {
        var products = await _repo.GetByIdsAsync(productIds);
        return products.Select(p => new { p.ProductId, p.Availability, p.Shipping });
    }

    [McpServerTool, Description("Get the attribute schema for a supported product category.")]
    public object? GetCategorySchema(
        [Description("The category to inspect.")] string category)
    {
        var schemas = new Dictionary<string, object>
        {
            ["laptops"] = new { attributes = new[] { "screenSize", "weightLbs", "batteryHours", "processor", "ram", "storage" } },
            ["tablets"] = new { attributes = new[] { "screenSize", "weightLbs", "batteryHours", "storageGB", "hasPen" } },
            ["headphones"] = new { attributes = new[] { "type", "noiseCancelling", "wireless", "batteryHours" } },
            ["monitors"] = new { attributes = new[] { "screenSize", "resolution", "panelType", "refreshRate" } }
        };

        return schemas.TryGetValue(category, out var schema) ? schema : null;
    }

    [McpServerTool, Description("Find related products from the same category.")]
    public async Task<IEnumerable<ProductDiscovery.Contracts.Models.Product>> GetRelatedProductsAsync(
        [Description("The seed product ID.")] string productId,
        [Description("Maximum number of related products to return.")] int? limit = null)
    {
        var product = await _repo.GetByIdsAsync([productId]);
        if (product.Count == 0)
        {
            return [];
        }

        var related = await _repo.SearchAsync(category: product[0].Category, top: limit ?? 5);
        return related.Where(p => p.ProductId != productId);
    }
}
