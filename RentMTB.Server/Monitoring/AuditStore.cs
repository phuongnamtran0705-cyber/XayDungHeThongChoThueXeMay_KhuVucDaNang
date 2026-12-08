using System.Text;
using System.Text.Json;
using System.IO;

namespace RentMTB.Server.Monitoring;

// Receives the already-redacted diagnostic copy, never the raw wire payload.
public sealed record AuditEntry(DateTime Time, string Kind, string Message);
public static class AuditStore
{
    public static string Folder { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RentMTB", "Audit");
    static readonly UTF8Encoding Utf8 = new(false);
    static readonly object Gate = new();
    public static void Append(AuditEntry entry)
    {
        lock (Gate)
        {
            Directory.CreateDirectory(Folder);
            File.AppendAllText(Path.Combine(Folder, $"audit-{entry.Time:yyyy-MM-dd}.jsonl"), JsonSerializer.Serialize(entry)+Environment.NewLine, Utf8);
        }
    }
    public static List<AuditEntry> Read(DateTime from, DateTime through, int? last = null)
    {
        lock (Gate)
        {
            var rows = new Queue<AuditEntry>();
            if (!Directory.Exists(Folder)) return new();
            foreach (string file in Directory.EnumerateFiles(Folder,"audit-????-??-??.jsonl").OrderBy(p=>p,StringComparer.Ordinal))
            {
                if (!DateTime.TryParseExact(Path.GetFileNameWithoutExtension(file)[6..],"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var date) || date < from.Date || date > through.Date) continue;
                foreach (string line in File.ReadLines(file,Utf8))
                {
                    // A process interruption can leave an incomplete last line. Skip only invalid records.
                    AuditEntry? row;
                    try { row=JsonSerializer.Deserialize<AuditEntry>(line); } catch(JsonException) { continue; }
                    if (row is null || row.Kind is null || row.Message is null || row.Time < from || row.Time > through) continue;
                    rows.Enqueue(row);
                    if(last.HasValue && rows.Count>last.Value) rows.Dequeue();
                }
            }
            return rows.ToList();
        }
    }
    public static void Export(string path, IReadOnlyList<AuditEntry> entries)
    {
        var ext=Path.GetExtension(path).ToLowerInvariant();
        if(ext is not (".txt" or ".log" or ".json")) throw new ArgumentException("Unsupported export format.");
        string full=Path.GetFullPath(path);
        // Never overwrite the internal audit store.
        string root=Path.GetFullPath(Folder).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
        if(full.StartsWith(root,StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Choose a folder outside the internal audit store.");
        if(ext==".json") File.WriteAllText(full,JsonSerializer.Serialize(entries,new JsonSerializerOptions{WriteIndented=true}),Utf8);
        else using(var writer=new StreamWriter(full,false,Utf8))
            foreach(var row in entries) writer.WriteLine(ext==".log"?$"{row.Time:O} [{row.Kind}] {row.Message}":$"{row.Time:yyyy-MM-dd HH:mm:ss} | {row.Kind} | {row.Message}");
    }
}
