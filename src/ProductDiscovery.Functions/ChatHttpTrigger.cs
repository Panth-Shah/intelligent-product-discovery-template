using System.Text.Json;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.DurableTask.Client;
using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Workflow;
using ProductDiscovery.Persistence;
using ProductDiscovery.Persistence.Repositories;

namespace ProductDiscovery.Functions;

public sealed class ChatHttpTrigger
{
    private readonly WorkflowExecutionRepository _workflowRepo;
    private readonly ILogger<ChatHttpTrigger> _logger;

    public ChatHttpTrigger(WorkflowExecutionRepository workflowRepo, ILogger<ChatHttpTrigger> logger)
    {
        _workflowRepo = workflowRepo;
        _logger = logger;
    }

    [Function("ChatEntry")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "chat")] HttpRequestData req,
        [DurableClient] DurableTaskClient durableClient)
    {
        var body = await req.ReadAsStringAsync();
        var request = JsonSerializer.Deserialize<ChatRequestPayload>(body!, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (request is null || string.IsNullOrWhiteSpace(request.Message))
        {
            var badRequest = req.CreateResponse(System.Net.HttpStatusCode.BadRequest);
            await badRequest.WriteAsJsonAsync(new { error = "Invalid request. Provide userId, tenantId, and message." });
            return badRequest;
        }

        request.TenantId ??= "contoso";
        request.UserId ??= "anonymous";

        var correlationId = Guid.NewGuid().ToString("N");

        _logger.LogInformation("Chat request from user {UserId} in tenant {TenantId}, correlationId={CorrelationId}",
            request.UserId, request.TenantId, correlationId);

        var workflow = await _workflowRepo.CreateAsync(
            request.TenantId, request.UserId, request.SessionId ?? "new", correlationId);

        var input = new OrchestratorInput(request, workflow.WorkflowInstanceId);
        var instanceId = await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(ChatOrchestrator.RunChatWorkflow), input);

        _logger.LogInformation("Started orchestration {InstanceId} for workflow {WorkflowId}",
            instanceId, workflow.WorkflowInstanceId);

        var metadata = await durableClient.WaitForInstanceCompletionAsync(
            instanceId, cancellation: new CancellationTokenSource(TimeSpan.FromSeconds(30)).Token);

        if (metadata?.IsCompleted == true)
        {
            var result = metadata.ReadOutputAs<ChatResponsePayload>();
            var okResponse = req.CreateResponse(System.Net.HttpStatusCode.OK);
            await okResponse.WriteAsJsonAsync(result);
            return okResponse;
        }

        var acceptedResponse = req.CreateResponse(System.Net.HttpStatusCode.Accepted);
        await acceptedResponse.WriteAsJsonAsync(new
        {
            instanceId,
            workflowInstanceId = workflow.WorkflowInstanceId,
            statusQueryUrl = $"/api/chat/status/{instanceId}",
            message = "Workflow is still processing. Poll the status URL."
        });
        return acceptedResponse;
    }

    [Function("ChatStatus")]
    public async Task<HttpResponseData> GetStatus(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "chat/status/{instanceId}")] HttpRequestData req,
        [DurableClient] DurableTaskClient durableClient,
        string instanceId)
    {
        var metadata = await durableClient.GetInstanceAsync(instanceId);

        if (metadata is null)
        {
            var notFound = req.CreateResponse(System.Net.HttpStatusCode.NotFound);
            await notFound.WriteAsJsonAsync(new { error = "Instance not found" });
            return notFound;
        }

        var response = req.CreateResponse(System.Net.HttpStatusCode.OK);
        await response.WriteAsJsonAsync(new
        {
            instanceId = metadata.InstanceId,
            status = metadata.RuntimeStatus.ToString(),
            createdAt = metadata.CreatedAt,
            lastUpdatedAt = metadata.LastUpdatedAt,
            output = metadata.IsCompleted ? metadata.ReadOutputAs<ChatResponsePayload>() : null
        });
        return response;
    }

    [Function("SeedData")]
    public async Task<HttpResponseData> Seed(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "seed")] HttpRequestData req,
        [FromServices] CosmosDbService cosmos,
        [FromServices] ProductRepository productRepo,
        [FromServices] UserProfileRepository userProfileRepo)
    {
        _logger.LogInformation("Initializing database and seeding data...");
        await cosmos.InitializeDatabaseAsync();

        var seedDataPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "seed");
        if (!Directory.Exists(seedDataPath))
        {
            seedDataPath = Path.Combine(AppContext.BaseDirectory, "data", "seed");
        }

        var productsFile = Path.Combine(seedDataPath, "products.json");
        if (File.Exists(productsFile))
        {
            var json = await File.ReadAllTextAsync(productsFile);
            var products = JsonSerializer.Deserialize<List<Contracts.Models.Product>>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
            if (products != null)
            {
                await productRepo.BulkUpsertAsync(products);
                _logger.LogInformation("Seeded {Count} products", products.Count);
            }
        }

        var usersFile = Path.Combine(seedDataPath, "users.json");
        if (File.Exists(usersFile))
        {
            var json = await File.ReadAllTextAsync(usersFile);
            var users = JsonSerializer.Deserialize<List<Contracts.Models.UserProfile>>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
            if (users != null)
            {
                foreach (var user in users)
                    await userProfileRepo.UpsertAsync(user);
                _logger.LogInformation("Seeded {Count} user profiles", users.Count);
            }
        }

        var response = req.CreateResponse(System.Net.HttpStatusCode.OK);
        await response.WriteAsJsonAsync(new { message = "Database initialized and seed data loaded." });
        return response;
    }
}

public class FromServicesAttribute : Attribute { }
