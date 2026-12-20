using Microsoft.Data.Sqlite;
using Xunit;

public sealed class NativeBuildTests
{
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
        Assert.Equal("4.5.2 community",Read("PRAGMA cipher_version"));
        Assert.Equal("3.39.2",Read("SELECT sqlite_version()"));
        Assert.Equal("libtomcrypt",Read("PRAGMA cipher_provider"));
        Assert.Equal("1.18.2",Read("PRAGMA cipher_provider_version"));
    }
}
