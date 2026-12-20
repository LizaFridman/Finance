using System.Runtime.InteropServices;
using SQLitePCL;

namespace Household.Storage;

// Configure SQLitePCLRaw once before Microsoft.Data.Sqlite opens any database.
// Use only our app-local Windows build, even if another SQLCipher is on PATH.
public static class SqlCipherRuntime
{
    static SqlCipherRuntime()
    {
        string path=Path.Combine(AppContext.BaseDirectory,"sqlcipher.dll");
        var library=NativeLibrary.Load(path);
        NativeLibrary.SetDllImportResolver(typeof(SQLite3Provider_sqlcipher).Assembly,
            (name,_,_)=>name=="sqlcipher" ? library : IntPtr.Zero);
        raw.SetProvider(new SQLite3Provider_sqlcipher());
        raw.FreezeProvider(true);
    }

    public static void Initialize() { }
}
