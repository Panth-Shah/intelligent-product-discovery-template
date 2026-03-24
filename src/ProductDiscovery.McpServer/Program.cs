using ProductDiscovery.Persistence;
using ProductDiscovery.Search;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCosmosDbPersistence();
builder.Services.AddSearchProviders();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseCors();
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTimeOffset.UtcNow }));
app.MapMcp("/api/mcp");

app.Run();
