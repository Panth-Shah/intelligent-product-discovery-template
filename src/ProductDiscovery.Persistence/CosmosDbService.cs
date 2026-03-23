using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ProductDiscovery.Persistence;

public sealed class CosmosDbService : IAsyncDisposable
{
    private readonly CosmosClient _client;
    private readonly Database _database;
    private readonly ILogger<CosmosDbService> _logger;

    public const string DatabaseName = "ProductDiscoveryChat";
    public const string UsersContainer = "users";
    public const string SessionsContainer = "sessions";
    public const string SessionMessagesContainer = "sessionMessages";
    public const string SessionSummariesContainer = "sessionSummaries";
    public const string WorkflowExecutionsContainer = "workflowExecutions";
    public const string RecommendationAuditContainer = "recommendationAudit";
    public const string ProductsContainer = "products";

    public CosmosDbService(IConfiguration configuration, ILogger<CosmosDbService> logger)
    {
        _logger = logger;
        var connectionString = configuration["CosmosDb:ConnectionString"]
            ?? "AccountEndpoint=https://localhost:8081/;AccountKey=C2y6yDjf5/R+ob0N8A7Cgv30VRDJIWEHLM+4QDU5DE2nQ9nDuVTqobD4b8mGGyPMbIZnqyMsEcaGQy67XIw/Jw==";
        var databaseName = configuration["CosmosDb:DatabaseName"] ?? DatabaseName;

        _client = new CosmosClient(connectionString, new CosmosClientOptions
        {
            SerializerOptions = new CosmosSerializationOptions
            {
                PropertyNamingPolicy = CosmosPropertyNamingPolicy.CamelCase
            },
            ConnectionMode = ConnectionMode.Gateway
        });
        _database = _client.GetDatabase(databaseName);
    }

    public Container GetContainer(string containerName) => _database.GetContainer(containerName);

    public async Task InitializeDatabaseAsync()
    {
        _logger.LogInformation("Initializing Cosmos DB database and containers...");

        var dbResponse = await _client.CreateDatabaseIfNotExistsAsync(DatabaseName, throughput: 1000);
        var db = dbResponse.Database;

        await db.CreateContainerIfNotExistsAsync(new ContainerProperties(UsersContainer, "/tenantId"));
        await db.CreateContainerIfNotExistsAsync(new ContainerProperties(SessionsContainer, "/userId"));
        await db.CreateContainerIfNotExistsAsync(new ContainerProperties(SessionMessagesContainer, "/sessionId"));
        await db.CreateContainerIfNotExistsAsync(new ContainerProperties(SessionSummariesContainer, "/sessionId"));
        await db.CreateContainerIfNotExistsAsync(new ContainerProperties(WorkflowExecutionsContainer, "/workflowInstanceId"));
        await db.CreateContainerIfNotExistsAsync(new ContainerProperties(RecommendationAuditContainer, "/userId"));
        await db.CreateContainerIfNotExistsAsync(new ContainerProperties(ProductsContainer, "/category"));

        _logger.LogInformation("Cosmos DB initialization completed.");
    }

    public ValueTask DisposeAsync()
    {
        _client.Dispose();
        return ValueTask.CompletedTask;
    }
}
