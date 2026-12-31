using FinancialAssistant.PublicApiGateway.Routing;
using FinancialAssistant.PublicApiGateway.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FinancialAssistant.PublicApiGateway.Tests;

public sealed class PulsoGatewayTests
{
    [Fact]
    public void OnlyExplicitEmailAuthenticationRoutesArePublic()
    {
        var services = new ServiceCollection();
        services.AddOptions();
        services.AddPulsoGateway(new string('s', 64));
        using var provider = services.BuildServiceProvider();
        var security = provider.GetRequiredService<IOptions<GatewaySecurityOptions>>();
        Assert.Equal("enforce", security.Value.Mode);
        _ = new GatewayAccessTokenValidator(security);
        Assert.Equal(new[] { "/auth/v1/register", "/auth/v1/sign-in", "/auth/v1/refresh" },
            security.Value.PublicEndpoints.Select(endpoint => endpoint.Path));
        Assert.All(security.Value.PublicEndpoints, endpoint => Assert.Equal("POST", endpoint.Method));
        var routes = new GatewayRouteCatalog(provider.GetRequiredService<IOptions<GatewayRouteMapOptions>>());
        Assert.Equal(18, routes.Routes.Count);
        var auth = Assert.Single(routes.Routes, route => route.RouteKey == "auth");
        Assert.Equal("auth", auth.RouteKey);
        Assert.Equal(GatewayAccessPolicies.Authenticated, auth.AccessPolicy);
        var destinations = new GatewayDestinationCatalog(provider.GetRequiredService<IOptions<GatewayDestinationMapOptions>>());
        Assert.Equal(4, destinations.Destinations.Count);
        var purchases = Assert.Single(routes.Routes, route => route.PublicPattern == "/purchases/v1");
        Assert.Equal(GatewayAccessPolicies.Authenticated, purchases.AccessPolicy);
        Assert.True(string.IsNullOrEmpty(purchases.CatchAllPattern));
        Assert.Equal(new[] { "GET", "POST" }, purchases.Methods);
        Assert.True(destinations.TryGetBaseAddress(purchases.InternalDestination, out var expenseAddress));
        Assert.Equal(new Uri("http://expense-api:8082"), expenseAddress);
        var incomes = Assert.Single(routes.Routes, route => route.PublicPattern == "/incomes/v1");
        Assert.Equal(GatewayAccessPolicies.Authenticated, incomes.AccessPolicy);
        Assert.True(string.IsNullOrEmpty(incomes.CatchAllPattern));
        Assert.Equal(new[] { "GET", "POST" }, incomes.Methods);
        Assert.True(destinations.TryGetBaseAddress(incomes.InternalDestination, out var incomeAddress));
        Assert.Equal(new Uri("http://income-api:8083"), incomeAddress);
        Assert.All(destinations.Destinations, destination => Assert.True(destination.Enabled));
        Assert.True(destinations.TryGetBaseAddress(auth.InternalDestination, out var address));
        Assert.Equal(new Uri("http://identity-api:8080"), address);
        var list = Assert.Single(routes.Routes, route => route.PublicPattern == "/wallets/v1");
        var select = Assert.Single(routes.Routes, route => route.PublicPattern == "/wallets/v1/default");
        Assert.Equal(new[] { "GET", "POST" }, list.Methods);
        Assert.Equal(new[] { "POST" }, select.Methods);
        var bank = Assert.Single(routes.Routes, route => route.PublicPattern == "/wallets/v1/monobank");
        Assert.Equal(new[] { "POST" }, bank.Methods);
        var preview = Assert.Single(routes.Routes, route => route.PublicPattern == "/wallets/v1/expense-preview");
        Assert.Equal(new[] { "POST" }, preview.Methods);
        var incomePreview = Assert.Single(routes.Routes, route => route.PublicPattern == "/wallets/v1/income-preview");
        Assert.Equal(new[] { "POST" }, incomePreview.Methods);
        var transfer = Assert.Single(routes.Routes, route => route.PublicPattern == "/wallets/v1/transfer-preview");
        Assert.Equal(new[] { "POST" }, transfer.Methods);
        var confirm = Assert.Single(routes.Routes, route => route.PublicPattern == "/wallets/v1/transfers");
        Assert.Equal(new[] { "POST" }, confirm.Methods);
        var loans = Assert.Single(routes.Routes, route => route.PublicPattern == "/wallets/v1/loans");
        Assert.Equal(new[] { "GET", "POST" }, loans.Methods);
        var loanPreview = Assert.Single(routes.Routes, route => route.PublicPattern == "/wallets/v1/loan-preview");
        Assert.Equal(new[] { "POST" }, loanPreview.Methods);
        var goals = Assert.Single(routes.Routes, route => route.PublicPattern == "/wallets/v1/goals");
        Assert.Equal(new[] { "GET", "POST" }, goals.Methods);
        var retire = Assert.Single(routes.Routes, route => route.PublicPattern == "/wallets/v1/goals/retire");
        Assert.Equal(new[] { "POST" }, retire.Methods);
        var reminder = Assert.Single(routes.Routes, route => route.PublicPattern == "/wallets/v1/reminder");
        Assert.Equal(new[] { "POST" }, reminder.Methods);
        var plan = Assert.Single(routes.Routes, route => route.PublicPattern == "/wallets/v1/weekly-plan");
        Assert.Equal(new[] { "POST" }, plan.Methods);
        var bills = Assert.Single(routes.Routes, route => route.PublicPattern == "/wallets/v1/bills");
        var release = Assert.Single(routes.Routes, route => route.PublicPattern == "/wallets/v1/bills/release");
        Assert.Equal(new[] { "POST" }, bills.Methods);
        Assert.Equal(new[] { "POST" }, release.Methods);
        foreach (var route in new[] { list, select, bank, preview, incomePreview, transfer, confirm, loans, loanPreview, goals, retire, bills, release, plan, reminder })
        {
            Assert.Equal(GatewayAccessPolicies.Authenticated, route.AccessPolicy);
            Assert.True(string.IsNullOrEmpty(route.CatchAllPattern));
            Assert.True(destinations.TryGetBaseAddress(route.InternalDestination, out var walletAddress));
            Assert.Equal(new Uri("http://wallet-api:8081"), walletAddress);
        }
    }
}
