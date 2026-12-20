using FinancialAssistant.Identity.Api;
using FinancialAssistant.Identity.Api.Endpoints;
using FinancialAssistant.Identity.Api.RateLimiting;
using FinancialAssistant.Identity.Application;
using FinancialAssistant.Identity.Infrastructure;
using FinancialAssistant.Identity.Infrastructure.Configuration;
using FinancialAssistant.Identity.Infrastructure.Health;
using FinancialAssistant.Shared.Hosting;
using FinancialAssistant.Shared.Observability;
using FinancialAssistant.Shared.Persistence;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;

var builder = FinancialAssistantHost.CreateBuilder(args, "identity");
var pulso = builder.Environment.IsEnvironment(PulsoSecrets.EnvironmentName);
if (pulso)
{
    if (builder.Configuration.GetValue<bool>("Pulso:Migrate"))
    {
        await PulsoIdentity.MigrateAsync();
        return;
    }

    PulsoIdentity.Configure(builder.Configuration);
}

builder.AddFinancialAssistantObservability();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc(
        "v1",
        new OpenApiInfo
        {
            Title = "Financial Assistant Identity API",
            Version = "v1",
            Description = "Versioned client-facing authentication contracts for mobile and web clients."
        });
    options.AddSecurityDefinition(
        "Bearer",
        new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Bearer access token issued by the Identity Service."
        });
});
builder.Services.AddIdentityApplication();
builder.Services.AddIdentityInfrastructure(builder.Configuration,
    pulso || builder.Environment.IsEnvironment(FinancialAssistantHost.NativeEnvironment));
builder.Services.AddIdentityRateLimiting(builder.Configuration);
builder.Services
    .AddFinancialAssistantHealthChecks()
    .AddCheck<IdentityReadinessHealthCheck>(
        "identity-configuration",
        tags: new[] { "ready" });

var app = builder.Build();
if (pulso)
{
    var store = app.Services.GetRequiredService<OwnedPostgresStore>();
    if (!await store.IsReadyAsync())
    {
        throw new InvalidOperationException("Pulso account storage unavailable.");
    }

    app.MapGet("/health/accounts", async (CancellationToken token) =>
        await store.IsReadyAsync(token) ? Results.Ok() : Results.StatusCode(503));
}

app.UseFinancialAssistantCorrelation();
if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
{
    app.UseSwagger(options => options.RouteTemplate = "openapi/{documentName}.json");
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/openapi/v1.json", "Financial Assistant Identity API v1"));
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Redirect("/health"));
app.MapFinancialAssistantHealthEndpoints();

app.MapGet(
    "/identity/info",
    (IHostEnvironment environment, IOptions<IdentityServiceOptions> options) => Results.Ok(new
    {
        service = options.Value.ServiceName,
        status = "running",
        environment = environment.EnvironmentName,
        storageProvider = options.Value.Storage.Provider,
        eventPublishingMode = options.Value.Events.Mode,
        rateLimitingEnabled = options.Value.RateLimiting.Enabled
    }));

app.MapIdentityContractEndpoints();

app.Run();

public partial class Program
{
}
