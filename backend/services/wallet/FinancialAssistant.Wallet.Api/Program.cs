using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using FinancialAssistant.Shared.Hosting;
using FinancialAssistant.Shared.Observability;
using FinancialAssistant.Shared.Persistence;
using FinancialAssistant.Wallet.Api;
using FinancialAssistant.Wallet.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
if (!builder.Environment.IsEnvironment(PulsoSecrets.EnvironmentName))
{
    throw new InvalidOperationException("The private wallet API requires the Pulso environment.");
}

builder.AddFinancialAssistantObservability();
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 4096);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow);
builder.Services.AddSingleton(_ => new RecordProtection(
    Convert.FromHexString(PulsoSecrets.Read("wallet_index")), "v1",
    new Dictionary<string, byte[]> { ["v1"] = Convert.FromHexString(PulsoSecrets.Read("wallet_encryption")) }));
builder.Services.AddSingleton(provider => new OwnedPostgresStore(
    new OwnedPostgresOptions(new StorageIdentity("wallet"), "pulso", 5432, PulsoSecrets.Read("wallet_runtime")),
    provider.GetRequiredService<RecordProtection>()));
builder.Services.AddSingleton<PostgresWalletStore>();
builder.Services.AddSingleton<MonobankLink>();
builder.Services.AddHttpClient("monobank", client => client.MaxResponseContentBufferSize = 2_000_000)
    .RemoveAllLoggers()
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        UseProxy = false
    });
builder.Services.AddFinancialAssistantHealthChecks()
    .AddCheck<OwnedStorageHealthCheck>("wallet_storage", tags: ["ready"]);
builder.Services.AddSingleton(provider =>
    new OwnedStorageHealthCheck(provider.GetRequiredService<OwnedPostgresStore>(), lifecycleDeliveryPending: false));
builder.Services.AddHttpClient("private", client => client.Timeout = TimeSpan.FromSeconds(5))
    .RemoveAllLoggers()
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        UseProxy = false
    });

var app = builder.Build();
app.UseFinancialAssistantCorrelation();
app.MapFinancialAssistantHealthEndpoints();

var wallets = app.MapGroup("/wallets/v1");
wallets.AddEndpointFilter(async (context, next) =>
{
    var http = context.HttpContext;
    http.Response.Headers.CacheControl = "no-store";
    var authorization = http.Request.Headers.Authorization;
    if (authorization.Count != 1 || !AuthenticationHeaderValue.TryParse(authorization[0], out var bearer) ||
        !bearer.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(bearer.Parameter))
    {
        return Results.Unauthorized();
    }

    // The gateway checks the signature. Identity also verifies the session has not been revoked.
    try
    {
        using var client = http.RequestServices.GetRequiredService<IHttpClientFactory>().CreateClient("private");
        using var request = new HttpRequestMessage(HttpMethod.Get, "http://127.0.0.1:8080/auth/v1/me");
        request.Headers.Authorization = bearer;
        using var response = await client.SendAsync(request, http.RequestAborted);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            return Results.Unauthorized();
        }

        response.EnsureSuccessStatusCode();
        var identity = await response.Content.ReadFromJsonAsync<SessionOwner>(http.RequestAborted);
        if (string.IsNullOrWhiteSpace(identity?.UserId))
        {
            return Results.StatusCode(503);
        }

        http.Items[typeof(SessionOwner)] = identity;
        http.Items[typeof(AuthenticationHeaderValue)] = bearer;
        return await next(context);
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Unauthorized();
    }
    catch (StorageConflictException)
    {
        return Results.Conflict();
    }
    catch (Exception error) when (error is HttpRequestException or OperationCanceledException
        or JsonException or StorageUnavailableException)
    {
        return Results.StatusCode(503);
    }
});

wallets.MapGet("", WalletEndpoints.ListAsync);
wallets.MapGet("/openings", WalletEndpoints.OpeningsAsync);
wallets.MapGet("/funded", WalletEndpoints.FundedAsync);
wallets.MapPost("", WalletEndpoints.CreateAsync);
wallets.MapPost("/default", WalletEndpoints.SetDefaultAsync);
wallets.MapPost("/income-preview", WalletEndpoints.PreviewIncomeAsync);
wallets.MapPost("/reminder", WalletEndpoints.ChangeReminderAsync);
wallets.MapPost("/weekly-plan", WalletEndpoints.SetPlanAsync);
wallets.MapPost("/bills", WalletEndpoints.AddBillAsync);
wallets.MapPost("/bills/release", WalletEndpoints.ReleaseBillAsync);
wallets.MapGet("/goals", WalletEndpoints.GoalsAsync);
wallets.MapPost("/goals", WalletEndpoints.AddGoalAsync);
wallets.MapPost("/goals/retire", WalletEndpoints.RetireGoalAsync);
wallets.MapGet("/loans", WalletEndpoints.LoansAsync);
wallets.MapPost("/loans", WalletEndpoints.ConfirmLoanAsync);
wallets.MapPost("/loan-preview", WalletEndpoints.PreviewLoanAsync);
wallets.MapPost("/transfers", WalletEndpoints.TransferAsync);
wallets.MapPost("/transfer-preview", WalletEndpoints.PreviewTransferAsync);
wallets.MapPost("/expense-preview", WalletEndpoints.PreviewAsync);
wallets.MapPost("/monobank", BankEndpoints.MonobankAsync);
app.Run();
