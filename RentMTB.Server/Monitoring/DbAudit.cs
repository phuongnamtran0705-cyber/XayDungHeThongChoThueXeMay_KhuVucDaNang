using System.Diagnostics;
using MySqlConnector;
namespace RentMTB.Server.Monitoring;

public static class DbAudit
{
    sealed record Context(Action<string> Log,string RequestId);
    static readonly AsyncLocal<Context?> Current=new();
    sealed class Scope(Context? previous):IDisposable { public void Dispose()=>Current.Value=previous; }
    public static IDisposable Begin(Action<string> log,string id){var previous=Current.Value;Current.Value=new(log,id);return new Scope(previous);}
    public static void Event(string message){var c=Current.Value;if(c!=null)c.Log($"DATABASE {c.RequestId} {message}");}
    public static void Failure(string message){var c=Current.Value;if(c!=null)c.Log($"ERROR DATABASE {c.RequestId} {message}");}
    // SQL templates are from source code, never parameter values or result rows.
    static async Task<T> Run<T>(MySqlCommand cmd,Func<Task<T>> execute){var sw=Stopwatch.StartNew();var sql=cmd.CommandText.Replace('\r',' ').Replace('\n',' ');if(sql.Length>700)sql=sql[..700]+" ...";Event("EXEC "+sql);try{var result=await execute();Event($"OK {sw.ElapsedMilliseconds} ms");return result;}catch(Exception ex){Failure($"{ex.GetType().Name} after {sw.ElapsedMilliseconds} ms");throw;}}
    public static Task<int> NonQuery(MySqlCommand cmd,CancellationToken ct)=>Run(cmd,()=>cmd.ExecuteNonQueryAsync(ct));
    public static Task<object?> Scalar(MySqlCommand cmd,CancellationToken ct)=>Run(cmd,()=>cmd.ExecuteScalarAsync(ct));
    public static Task<MySqlDataReader> Reader(MySqlCommand cmd,CancellationToken ct)=>Run(cmd,()=>cmd.ExecuteReaderAsync(ct));
}
