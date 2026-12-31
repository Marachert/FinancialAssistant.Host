using FinancialAssistant.PublicApiGateway.Security;
using Microsoft.Extensions.Options;

namespace FinancialAssistant.PublicApiGateway.Routing;

public static class PulsoGateway
{
    public static void AddPulsoGateway(this IServiceCollection services, string signingKey)
    {
        // Use a separate catalog: array binding would retain unrelated development routes.
        services.AddSingleton(Options.Create(new GatewaySecurityOptions
        {
            Mode = "enforce",
            AccessTokenSigningKey = signingKey,
            PublicEndpoints =
            [
                new() { Method = "POST", Path = "/auth/v1/register" },
                new() { Method = "POST", Path = "/auth/v1/sign-in" },
                new() { Method = "POST", Path = "/auth/v1/refresh" }
            ]
        }));
        services.AddSingleton(Options.Create(new GatewayRouteMapOptions
        {
            Routes =
            [
                new()
                {
                    RouteKey = "auth",
                    PublicPattern = "/auth",
                    CatchAllPattern = "/auth/{**gatewayPath}",
                    ServiceOwner = "Auth Service",
                    InternalDestination = "auth-service",
                    AccessPolicy = GatewayAccessPolicies.Authenticated,
                    Status = GatewayRouteStatuses.Active,
                    Methods = ["GET", "POST"]
                },
                WalletRoute("wallets", "/wallets/v1", ["GET", "POST"]),
                WalletRoute("wallet-default", "/wallets/v1/default", ["POST"]),
                WalletRoute("wallet-income-preview", "/wallets/v1/income-preview", ["POST"]),
                WalletRoute("wallet-reminder", "/wallets/v1/reminder", ["POST"]),
                WalletRoute("wallet-weekly-plan", "/wallets/v1/weekly-plan", ["POST"]),
                WalletRoute("wallet-bills", "/wallets/v1/bills", ["POST"]),
                WalletRoute("wallet-release-bill", "/wallets/v1/bills/release", ["POST"]),
                WalletRoute("wallet-goals", "/wallets/v1/goals", ["GET", "POST"]),
                WalletRoute("wallet-retire-goal", "/wallets/v1/goals/retire", ["POST"]),
                WalletRoute("wallet-loans", "/wallets/v1/loans", ["GET", "POST"]),
                WalletRoute("wallet-loan-preview", "/wallets/v1/loan-preview", ["POST"]),
                WalletRoute("wallet-transfers", "/wallets/v1/transfers", ["POST"]),
                WalletRoute("wallet-transfer-preview", "/wallets/v1/transfer-preview", ["POST"]),
                WalletRoute("wallet-expense-preview", "/wallets/v1/expense-preview", ["POST"]),
                WalletRoute("wallet-monobank", "/wallets/v1/monobank", ["POST"]),
                new()
                {
                    RouteKey = "purchases",
                    PublicPattern = "/purchases/v1",
                    ServiceOwner = "Expense Service",
                    InternalDestination = "expense-service",
                    AccessPolicy = GatewayAccessPolicies.Authenticated,
                    Status = GatewayRouteStatuses.Active,
                    Methods = ["GET", "POST"]
                },
                new()
                {
                    RouteKey = "incomes",
                    PublicPattern = "/incomes/v1",
                    ServiceOwner = "Income Service",
                    InternalDestination = "income-service",
                    AccessPolicy = GatewayAccessPolicies.Authenticated,
                    Status = GatewayRouteStatuses.Active,
                    Methods = ["GET", "POST"]
                }
            ]
        }));
        services.AddSingleton(Options.Create(new GatewayDestinationMapOptions
        {
            Destinations =
            [
                new() { DestinationKey = "auth-service", BaseAddress = "http://identity-api:8080", Enabled = true },
                new() { DestinationKey = "wallet-service", BaseAddress = "http://wallet-api:8081", Enabled = true },
                new() { DestinationKey = "expense-service", BaseAddress = "http://expense-api:8082", Enabled = true },
                new() { DestinationKey = "income-service", BaseAddress = "http://income-api:8083", Enabled = true }
            ]
        }));
    }

    private static GatewayRouteDefinition WalletRoute(string key, string path, string[] methods) => new()
    {
        RouteKey = key,
        PublicPattern = path,
        ServiceOwner = "Wallet Service",
        InternalDestination = "wallet-service",
        AccessPolicy = GatewayAccessPolicies.Authenticated,
        Status = GatewayRouteStatuses.Active,
        Methods = methods
    };
}
