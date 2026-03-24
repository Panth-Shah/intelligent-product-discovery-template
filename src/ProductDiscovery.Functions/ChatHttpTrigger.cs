using System.Text.Json;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using ProductDiscovery.Contracts.Workflow;
using ProductDiscovery.Persistence;
using ProductDiscovery.Persistence.Repositories;
using ProductDiscovery.Workflow;

namespace ProductDiscovery.Functions;

public sealed class ChatHttpTrigger
{
    private readonly WorkflowExecutionRepository _workflowRepo;
    private readonly IProductDiscoveryWorkflowDispatcher _dispatcher;
    private readonly ILogger<ChatHttpTrigger> _logger;

    public ChatHttpTrigger(
        WorkflowExecutionRepository workflowRepo,
        IProductDiscoveryWorkflowDispatcher dispatcher,
        ILogger<ChatHttpTrigger> logger)
    {
        _workflowRepo = workflowRepo;
        _dispatcher = dispatcher;
        _logger = logger;
    }

    [Function("ChatEntry")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "chat")] HttpRequestData req)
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

        var handle = await _dispatcher.StartAsync(request, workflow.WorkflowInstanceId);
        var completed = await Task.WhenAny(handle.Completion, Task.Delay(TimeSpan.FromSeconds(30)));

        if (completed == handle.Completion)
        {
            var okResponse = req.CreateResponse(System.Net.HttpStatusCode.OK);
            await okResponse.WriteAsJsonAsync(await handle.Completion);
            return okResponse;
        }

        var acceptedResponse = req.CreateResponse(System.Net.HttpStatusCode.Accepted);
        await acceptedResponse.WriteAsJsonAsync(new
        {
            instanceId = workflow.WorkflowInstanceId,
            workflowInstanceId = workflow.WorkflowInstanceId,
            statusQueryUrl = $"/api/chat/status/{workflow.WorkflowInstanceId}",
            message = "Workflow is still processing. Poll the status URL."
        });
        return acceptedResponse;
    }

    [Function("ChatStatus")]
    public async Task<HttpResponseData> GetStatus(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "chat/status/{instanceId}")] HttpRequestData req,
        string instanceId)
    {
        var workflow = await _workflowRepo.GetAsync(instanceId);

        if (workflow is null)
        {
            var notFound = req.CreateResponse(System.Net.HttpStatusCode.NotFound);
            await notFound.WriteAsJsonAsync(new { error = "Instance not found" });
            return notFound;
        }

        var response = req.CreateResponse(System.Net.HttpStatusCode.OK);
        await response.WriteAsJsonAsync(new
        {
            instanceId = workflow.WorkflowInstanceId,
            status = workflow.Status,
            createdAt = workflow.StartedAt,
            lastUpdatedAt = workflow.UpdatedAt,
            currentStage = workflow.CurrentStage,
            output = workflow.Status == "completed" ? workflow.Output : null,
            error = workflow.Error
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
                {
                    await userProfileRepo.UpsertAsync(user);
                }

                _logger.LogInformation("Seeded {Count} user profiles", users.Count);
            }
        }

        var response = req.CreateResponse(System.Net.HttpStatusCode.OK);
        await response.WriteAsJsonAsync(new { message = "Database initialized and seed data loaded." });
        return response;
    }
}

public class FromServicesAttribute : Attribute { }
