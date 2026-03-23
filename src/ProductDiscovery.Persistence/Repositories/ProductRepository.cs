using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Models;

namespace ProductDiscovery.Persistence.Repositories;

public sealed class ProductRepository
{
    private readonly Container _container;
    private readonly ILogger<ProductRepository> _logger;

    public ProductRepository(CosmosDbService cosmos, ILogger<ProductRepository> logger)
    {
        _container = cosmos.GetContainer(CosmosDbService.ProductsContainer);
        _logger = logger;
    }

    public async Task<Product?> GetAsync(string productId, string category, CancellationToken ct = default)
    {
        try
        {
            var response = await _container.ReadItemAsync<Product>(productId, new PartitionKey(category), cancellationToken: ct);
            return response.Resource;
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<List<Product>> GetByIdsAsync(IEnumerable<string> productIds, CancellationToken ct = default)
    {
        var idList = string.Join(",", productIds.Select(id => $"'{id}'"));
        var query = new QueryDefinition($"SELECT * FROM c WHERE c.productId IN ({idList})");

        var results = new List<Product>();
        using var feed = _container.GetItemQueryIterator<Product>(query);
        while (feed.HasMoreResults)
        {
            var response = await feed.ReadNextAsync(ct);
            results.AddRange(response);
        }
        return results;
    }

    public async Task<List<Product>> SearchAsync(string? category = null, decimal? maxPrice = null,
        string? brand = null, bool? inStock = null, int top = 50, CancellationToken ct = default)
    {
        var conditions = new List<string>();
        var qd = new QueryDefinition("");

        if (category != null)
            conditions.Add("c.category = @category");
        if (maxPrice.HasValue)
            conditions.Add("c.price <= @maxPrice");
        if (brand != null)
            conditions.Add("c.brand = @brand");
        if (inStock == true)
            conditions.Add("c.availability.inStock = true");

        var where = conditions.Count > 0 ? $"WHERE {string.Join(" AND ", conditions)}" : "";
        var sql = $"SELECT TOP {top} * FROM c {where} ORDER BY c.rating DESC";

        qd = new QueryDefinition(sql);
        if (category != null) qd = qd.WithParameter("@category", category);
        if (maxPrice.HasValue) qd = qd.WithParameter("@maxPrice", maxPrice.Value);
        if (brand != null) qd = qd.WithParameter("@brand", brand);

        var results = new List<Product>();
        using var feed = _container.GetItemQueryIterator<Product>(qd);
        while (feed.HasMoreResults)
        {
            var response = await feed.ReadNextAsync(ct);
            results.AddRange(response);
        }
        return results;
    }

    public async Task UpsertAsync(Product product, CancellationToken ct = default)
    {
        product.Id = product.ProductId;
        await _container.UpsertItemAsync(product, new PartitionKey(product.Category), cancellationToken: ct);
    }

    public async Task BulkUpsertAsync(IEnumerable<Product> products, CancellationToken ct = default)
    {
        foreach (var product in products)
        {
            await UpsertAsync(product, ct);
        }
        _logger.LogInformation("Bulk upserted products into Cosmos DB");
    }
}
