using FinancialAssistant.Shared.Hosting;
using FinancialAssistant.Shared.Persistence;
using FinancialAssistant.Wallet.Domain;
using FinancialAssistant.Wallet.Infrastructure;
using Npgsql;

if (args is not (["migrate"] or ["seed"] or ["verify"]))
{
    return 2;
}

try
{
    var migration = args[0] == "migrate";
    var password = PulsoSecrets.Read(migration ? "wallet_migration" : "wallet_runtime");
    var options = new OwnedPostgresOptions(new StorageIdentity("wallet"), "pulso", 5432, password);
    using var protection = new RecordProtection(Convert.FromHexString(PulsoSecrets.Read("wallet_index")), "v1",
        new Dictionary<string, byte[]> { ["v1"] = Convert.FromHexString(PulsoSecrets.Read("wallet_encryption")) });

    if (migration)
    {
        await OwnedPostgresStore.MigrateAsync(options, protection);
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
            GRANT SELECT, INSERT, UPDATE, DELETE ON fa_wallet.records TO fa_wallet;
            GRANT SELECT ON fa_wallet.schema_versions, fa_wallet.encryption_keys TO fa_wallet;
            """, connection);
        await grant.ExecuteNonQueryAsync();
        return 0;
    }

    // Only the disposable verification profile mounts this per-run fixture identifier.
    var fixture = PulsoSecrets.Read("wallet_fixture");
    var owner = "fixture-a-" + fixture;
    var other = "fixture-b-" + fixture;
    var cash = new Guid(fixture[..32]);
    var card = new Guid(fixture[32..]);
    await using var storage = new OwnedPostgresStore(options, protection);
    var wallets = new PostgresWalletStore(storage);
    if (args[0] == "seed")
    {
        if ((await wallets.ReadAsync(owner)).Items.Count != 0 || (await wallets.ReadAsync(other)).Items.Count != 0)
        {
            return 3;
        }

        await Task.WhenAll(
            wallets.AddAsync(owner, new PersonalWallet(cash, owner, "Cash", WalletKind.Cash, "UAH", 150.01m)),
            wallets.AddAsync(owner, new PersonalWallet(card, owner, "Card", WalletKind.CreditCard, "UAH", -25.10m, 300m)));
        await wallets.SetDefaultAsync(owner, card);
        await wallets.AddAsync(other, new PersonalWallet(cash, other, "Other", WalletKind.DebitCard, "EUR", 7.50m));
        try
        {
            await wallets.SetDefaultAsync(other, card);
            return 4;
        }
        catch (InvalidOperationException) { /* The card belongs only to the first owner. */ }
    }

    var first = await wallets.ReadAsync(owner);
    var second = await wallets.ReadAsync(other);
    if (first.Items.Count != 2 || first.DefaultWalletId != card || first.Resolve().UnusedCredit != 274.90m ||
        first.Totals().Single() != new WalletTotals("UAH", 150.01m, 25.10m) ||
        second.Items.Count != 1 || second.DefaultWalletId != cash ||
        second.Totals().Single() != new WalletTotals("EUR", 7.50m, 0m))
    {
        return 5;
    }

    if (!await SyntheticBank.CheckAsync(storage, owner, other, cash, card, args[0] == "verify") ||
        (await wallets.ReadAsync(owner)).Totals().Single() != first.Totals().Single())
    {
        return 6;
    }

    Console.WriteLine("Pulso wallet fixture passed: " + args[0]);
    return 0;
}
catch (Exception)
{
    Console.Error.WriteLine("Pulso wallet fixture failed: " + args[0]);
    return 1;
}
