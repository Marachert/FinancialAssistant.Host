using System.Diagnostics;
using FinancialAssistant.PublicApiGateway.Diagnostics;
using FinancialAssistant.PublicApiGateway.Observability;
using FinancialAssistant.PublicApiGateway.RateLimiting;
using FinancialAssistant.PublicApiGateway.Routing;
using FinancialAssistant.PublicApiGateway.Security;
using FinancialAssistant.Shared.Hosting;
using FinancialAssistant.Shared.Observability;
using Microsoft.Extensions.Options;

var builder = FinancialAssistantHost.CreateBuilder(args, "gateway");

builder.AddWindowsNativeGatewayProfile();

builder.AddFinancialAssistantObservability();
builder.Services
    .AddFinancialAssistantHealthChecks()
    .AddCheck<GatewayReadinessHealthCheck>("gateway_configuration", tags: ["ready"]);
builder.Services.Configure<CorrelationOptions>(builder.Configuration.GetSection("Gateway:Correlation"));
if (builder.Environment.IsEnvironment(PulsoSecrets.EnvironmentName))
{
    builder.Services.AddPulsoGateway(PulsoSecrets.Read("signing"));
}
else
{
    builder.Services.Configure<GatewaySecurityOptions>(builder.Configuration.GetSection("Gateway:Security"));
    builder.Services.Configure<GatewayRouteMapOptions>(builder.Configuration.GetSection("Gateway:RouteMap"));
    builder.Services.Configure<GatewayDestinationMapOptions>(builder.Configuration.GetSection("Gateway:DestinationMap"));
}
builder.Services.Configure<GatewayRateLimitOptions>(builder.Configuration.GetSection("Gateway:RateLimiting"));
builder.Services.Configure<GatewayDownstreamAuthenticationOptions>(
    builder.Configuration.GetSection("Gateway:DownstreamAuthentication"));
builder.Services.AddSingleton<GatewayDiagnosticsClock>();
builder.Services.AddSingleton<GatewayRouteCatalog>();
builder.Services.AddSingleton<GatewayDestinationCatalog>();
builder.Services.AddSingleton<GatewayAccessTokenValidator>();
builder.Services.AddSingleton<GatewaySecurityBoundary>();
builder.Services.AddSingleton<GatewayRateLimitCatalog>();
builder.Services.AddSingleton<GatewayRateLimitPartitioner>();
builder.Services.AddSingleton<GatewayRateLimiter>();
builder.Services
    .AddHttpClient<GatewayRequestDispatcher>(client => client.Timeout = Timeout.InfiniteTimeSpan);

var app = builder.Build();

_ = app.Services.GetRequiredService<GatewayAccessTokenValidator>();

app.UseNativeHttpsPerimeter();

app.UseMiddleware<CorrelationMiddleware>();
app.UseMiddleware<GatewayExceptionMiddleware>();
app.UseMiddleware<GatewayRateLimitMiddleware>();

app.MapGet("/", () => Results.Redirect("/health"));

app.MapFinancialAssistantHealthEndpoints();
app.MapGatewayDiagnostics();

app.MapGet(
    "/gateway/info",
    (
        HttpContext context,
        IHostEnvironment environment,
        GatewayRouteCatalog routeCatalog,
        GatewayRateLimitCatalog rateLimitCatalog,
        IOptions<GatewaySecurityOptions> securityOptions) => Results.Ok(new
        {
            service = "financial-assistant-public-api-gateway",
            status = "running",
            environment = environment.EnvironmentName,
            routeCount = routeCatalog.Routes.Count,
            securityMode = securityOptions.Value.Mode,
            publicEndpointCount = securityOptions.Value.PublicEndpoints.Length,
            rateLimitingEnabled = rateLimitCatalog.Enabled,
            rateLimitPolicyCount = rateLimitCatalog.PolicyCount,
            correlationId = CorrelationHeaders.GetCorrelationId(context),
            traceId = Activity.Current?.TraceId.ToString()
        }));

app.MapGatewayRouteMap();

app.Run();

public partial class Program
{
}
