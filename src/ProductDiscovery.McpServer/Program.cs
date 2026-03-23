using ProductDiscovery.Persistence;
using ProductDiscovery.Search;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCosmosDbPersistence();
builder.Services.AddSearchProviders();
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTimeOffset.UtcNow }));

ProductDiscovery.McpServer.Tools.SessionMemoryTools.MapEndpoints(app);
ProductDiscovery.McpServer.Tools.UserProfileTools.MapEndpoints(app);
ProductDiscovery.McpServer.Tools.SearchTools.MapEndpoints(app);
ProductDiscovery.McpServer.Tools.ProductCatalogTools.MapEndpoints(app);
ProductDiscovery.McpServer.Tools.RankingPolicyTools.MapEndpoints(app);

app.Run();
