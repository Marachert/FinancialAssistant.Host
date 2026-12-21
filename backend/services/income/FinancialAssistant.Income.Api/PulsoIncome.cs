using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using FinancialAssistant.Income.Contracts;
using FinancialAssistant.Income.Domain;
using FinancialAssistant.Income.Infrastructure.Persistence;
using FinancialAssistant.Shared.Hosting;
using FinancialAssistant.Shared.Observability;
using FinancialAssistant.Shared.Persistence;
using Npgsql;

namespace FinancialAssistant.Income.Api;

internal static class PulsoIncome
{
    public static async Task RunAsync(WebApplicationBuilder builder)
    {
        var migrate = builder.Configuration.GetValue<bool>("Pulso:Migrate");
        var password = PulsoSecrets.Read(migrate ? "income_migration" : "income_runtime");
        var options = new OwnedPostgresOptions(new StorageIdentity("income"), "pulso", 5432, password);
        if (migrate)
        {
            using var protection = Protection();
            await OwnedPostgresStore.MigrateAsync(options, protection);
            await GrantRuntimeAsync(options, password);
            return;
        }

        builder.WebHost.ConfigureKestrel(server => server.Limits.MaxRequestBodySize = 4096);
        builder.Services.ConfigureHttpJsonOptions(json =>
            json.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow);
        builder.Services.AddSingleton(_ => Protection());
        builder.Services.AddSingleton(provider => new OwnedPostgresStore(options, provider.GetRequiredService<RecordProtection>()));
        builder.Services.AddSingleton<IncomePersistenceContext>();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<WalletIncomeService>();
        builder.Services.AddHttpClient("private", client => client.Timeout = TimeSpan.FromSeconds(5))
            .RemoveAllLoggers()
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                UseProxy = false
            });
        builder.Services.AddFinancialAssistantHealthChecks()
            .AddCheck<OwnedStorageHealthCheck>("income_storage", tags: ["ready"]);
        builder.Services.AddSingleton(provider =>
            new OwnedStorageHealthCheck(provider.GetRequiredService<OwnedPostgresStore>(), lifecycleDeliveryPending: false));

        var app = builder.Build();
        app.UseFinancialAssistantCorrelation();
        app.MapFinancialAssistantHealthEndpoints();
        var incomes = app.MapGroup("/incomes/v1");
        incomes.MapGet("", (HttpContext http, WalletIncomeService service) =>
            ExecuteAsync(http, async (client, bearer, token) =>
            {
                var records = await service.ListAsync(client, bearer, token);
                return Results.Ok(new
                {
                    count = records.Count,
                    items = records.OrderByDescending(item => item.ConfirmedAtUtc).Take(50).Select(Receipt),
                    totals = Totals(records)
                });
            }));
        // Loopback consumer only: Wallet needs totals, not transaction details.
        incomes.MapGet("/totals", (HttpContext http, WalletIncomeService service) =>
            ExecuteAsync(http, async (client, bearer, token) =>
                Results.Ok(Totals(await service.ListAsync(client, bearer, token)))));
        incomes.MapPost("", (HttpContext http, WalletIncomeService service, WalletIncome income) =>
            ExecuteAsync(http, async (client, bearer, token) =>
            {
                var result = await service.ConfirmAsync(client, bearer, income, token);
                return Results.Json(Receipt(result.Record), statusCode: result.Created ? 201 : 200);
            }));
        await app.RunAsync();
    }

    private static object Totals(IReadOnlyList<IncomeRecord> records) =>
        records.GroupBy(item => new { item.WalletId, item.Currency })
            .Select(group => new
            {
                group.Key.WalletId,
                group.Key.Currency,
                amount = Money(group.Sum(item => item.Amount))
            });

    private static string Money(decimal amount) => amount.ToString("F2", CultureInfo.InvariantCulture);

    private static object Receipt(IncomeRecord record) => new
    {
        record.TransactionId,
        record.WalletId,
        amount = Money(record.Amount),
        record.Currency,
        record.CategoryId,
        record.Merchant,
        record.Date,
        record.Status
    };

    private static async Task<IResult> ExecuteAsync(HttpContext http,
        Func<HttpClient, AuthenticationHeaderValue, CancellationToken, Task<IResult>> operation)
    {
        http.Response.Headers.CacheControl = "no-store";
        var authorization = http.Request.Headers.Authorization;
        if (authorization.Count != 1 || !AuthenticationHeaderValue.TryParse(authorization[0], out var bearer))
        {
            return Results.Unauthorized();
        }

        try
        {
            using var client = http.RequestServices.GetRequiredService<IHttpClientFactory>().CreateClient("private");
            return await operation(client, bearer, http.RequestAborted);
        }
        catch (UnauthorizedAccessException) { return Results.Unauthorized(); }
        catch (IncomeWalletUnavailableException) { return Results.NotFound(); }
        catch (IncomeBalanceException) { return Results.UnprocessableEntity(); }
        catch (ArgumentException) { return Results.BadRequest(); }
        catch (FinancialConfirmationConflictException) { return Results.Conflict(); }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException
            or JsonException or StorageUnavailableException or StorageConflictException)
        {
            return Results.StatusCode(503);
        }
    }

    private static RecordProtection Protection() => new(
        Convert.FromHexString(PulsoSecrets.Read("income_index")), "v1",
        new Dictionary<string, byte[]> { ["v1"] = Convert.FromHexString(PulsoSecrets.Read("income_encryption")) });

    private static async Task GrantRuntimeAsync(OwnedPostgresOptions options, string password)
    {
        var settings = new NpgsqlConnectionStringBuilder
        {
            Host = "127.0.0.1",
            Port = options.Port,
            Database = options.Database,
            Username = options.Identity.MigrationRole,
            Password = password,
            SslMode = SslMode.Disable,
            Timeout = 3,
            CommandTimeout = 5,
            Pooling = false
        };
        await using var connection = new NpgsqlConnection(settings.ConnectionString);
        await connection.OpenAsync();
        await using var grant = new NpgsqlCommand("""
            GRANT SELECT, INSERT, UPDATE, DELETE ON fa_income.records TO fa_income;
            GRANT SELECT ON fa_income.schema_versions, fa_income.encryption_keys TO fa_income;
            """, connection);
        await grant.ExecuteNonQueryAsync();
    }
}
