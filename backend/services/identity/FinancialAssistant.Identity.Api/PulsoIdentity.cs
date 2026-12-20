using FinancialAssistant.Identity.Infrastructure.Configuration;
using FinancialAssistant.Identity.Infrastructure.Persistence;
using FinancialAssistant.Shared.Hosting;
using FinancialAssistant.Shared.Persistence;
using Npgsql;

namespace FinancialAssistant.Identity.Api;

internal static class PulsoIdentity
{
    private const string Database = "pulso";

    public static void Configure(ConfigurationManager configuration)
    {
        var storage = Storage("runtime");
        configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Identity:Storage:Provider"] = "PostgreSQL",
            ["Identity:Storage:Environment"] = "pulso",
            ["Identity:Storage:Postgres:Database"] = Database,
            ["Identity:Storage:Postgres:Port"] = "5432",
            ["Identity:Storage:Postgres:Password"] = storage.Password,
            ["Identity:Storage:Postgres:IndexKey"] = storage.IndexKey,
            ["Identity:Storage:Postgres:ActiveEncryptionKeyId"] = "v1",
            ["Identity:Storage:Postgres:EncryptionKeys:v1"] = storage.EncryptionKeys["v1"],
            ["Identity:Authentication:RuntimeAdapter"] = "NativePostgres",
            ["Identity:Authentication:AccessTokenSigningKey"] = PulsoSecrets.Read("signing"),
            ["Identity:Authentication:LookupHmacKey"] = PulsoSecrets.Read("lookup"),
            ["Identity:Authentication:RefreshTokenHashKey"] = PulsoSecrets.Read("refresh"),
            ["Identity:Providers:IdentifierHmacKey"] = PulsoSecrets.Read("provider"),
            ["Identity:Providers:Phone:Enabled"] = "false",
            ["Identity:Providers:Google:Enabled"] = "false",
            ["Identity:Providers:Apple:Enabled"] = "false",
            ["Identity:Events:Mode"] = "DurableOutboxPendingTransport",
            ["Identity:Events:UserIdHmacKey"] = PulsoSecrets.Read("events")
        });
    }

    private static IdentityPostgresOptions Storage(string passwordFile) => new()
    {
        Database = Database,
        Port = 5432,
        Password = PulsoSecrets.Read(passwordFile),
        IndexKey = Convert.ToBase64String(Convert.FromHexString(PulsoSecrets.Read("index"))),
        ActiveEncryptionKeyId = "v1",
        EncryptionKeys = new() { ["v1"] = Convert.ToBase64String(Convert.FromHexString(PulsoSecrets.Read("encryption"))) }
    };

    public static async Task MigrateAsync()
    {
        var storage = Storage("migration");
        using var protection = NativeIdentityPersistence.CreateProtection(storage);
        var options = NativeIdentityPersistence.CreateOptions(storage);
        await OwnedPostgresStore.MigrateAsync(options, protection);

        // Run as the schema owner only in the one-shot migration container.
        var connection = new NpgsqlConnectionStringBuilder
        {
            Host = "127.0.0.1",
            Port = options.Port,
            Database = options.Database,
            Username = options.Identity.MigrationRole,
            Password = storage.Password,
            SslMode = SslMode.Disable,
            Timeout = 3,
            CommandTimeout = 5,
            Pooling = false
        };
        await using var db = new NpgsqlConnection(connection.ConnectionString);
        await db.OpenAsync();
        await using var grant = new NpgsqlCommand("""
            GRANT SELECT, INSERT, UPDATE, DELETE ON fa_identity.records TO fa_identity;
            GRANT SELECT ON fa_identity.schema_versions, fa_identity.encryption_keys TO fa_identity;
            """, db);
        await grant.ExecuteNonQueryAsync();
    }
}
