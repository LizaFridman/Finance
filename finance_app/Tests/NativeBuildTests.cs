using Microsoft.Data.Sqlite;
using Xunit;

public sealed class NativeBuildTests
{
    // Some tests use raw connections before creating a Vault.
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Setup() => Household.Storage.SqlCipherRuntime.Initialize();

    [Fact]
    public void WindowsPreviewReportsReviewedNativeComponents()
    {
        using var db=new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource=":memory:", Password=Guid.NewGuid().ToString("N"), Pooling=false
        }.ToString());
        db.Open();
        string Read(string sql)
        {
            using var query=db.CreateCommand();
            query.CommandText=sql;
            return Assert.IsType<string>(query.ExecuteScalar());
        }

        // Drift requires checking the replacement and updating its packaged notices.
        Assert.Equal("4.22.0 community",Read("PRAGMA cipher_version"));
        Assert.Equal("3.55.0",Read("SELECT sqlite_version()"));
        Assert.Equal("openssl",Read("PRAGMA cipher_provider"));
        Assert.Equal("OpenSSL 3.5.10 1 Dec 2026",Read("PRAGMA cipher_provider_version"));
        using var process=System.Diagnostics.Process.GetCurrentProcess();
        var loaded=Assert.Single(process.Modules.Cast<System.Diagnostics.ProcessModule>(),
            module=>string.Equals(module.ModuleName,"sqlcipher.dll",StringComparison.OrdinalIgnoreCase));
        Assert.Equal(Path.Combine(AppContext.BaseDirectory,"sqlcipher.dll"),loaded.FileName,ignoreCase:true);
        Assert.Equal(1L,ReadOption("TEMP_STORE=3"));
        Assert.Equal(1L,ReadOption("THREADSAFE=1"));

        long ReadOption(string option)
        {
            using var query=db.CreateCommand();
            query.CommandText="SELECT sqlite_compileoption_used($option)";
            query.Parameters.AddWithValue("$option",option);
            return Assert.IsType<long>(query.ExecuteScalar());
        }
    }
}
