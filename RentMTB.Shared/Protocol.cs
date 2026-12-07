using System.Buffers.Binary;
using System.Text.Json;
namespace RentMTB.Shared;
public record Request(string RequestId, string Action, JsonElement Data);
public record Response(string RequestId, bool Success, string Message, JsonElement Data);
public static class PacketHelper {
 public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
 public static Request Make(string action, object? data = null) => new(Guid.NewGuid().ToString("N"), action, JsonSerializer.SerializeToElement(data, Options));
 public static Response Reply(Request req, bool ok, string message, object? data = null) => new(req.RequestId, ok, message, JsonSerializer.SerializeToElement(data, Options));
 public static async Task WriteAsync<T>(Stream stream, T value, CancellationToken ct) {
  byte[] payload = JsonSerializer.SerializeToUtf8Bytes(value, Options);
  if(payload.Length > 4*1024*1024) throw new IOException("Packet too large");
  byte[] header = new byte[4]; BinaryPrimitives.WriteInt32BigEndian(header,payload.Length);
  await stream.WriteAsync(header,ct); await stream.WriteAsync(payload,ct);
 }
 public static async Task<T> ReadAsync<T>(Stream stream, CancellationToken ct) where T : class {
  byte[] header = new byte[4]; await stream.ReadExactlyAsync(header,ct);
  int size = BinaryPrimitives.ReadInt32BigEndian(header);
  if(size <= 0 || size > 4*1024*1024) throw new IOException("Invalid packet size");
  byte[] payload = new byte[size]; await stream.ReadExactlyAsync(payload,ct);
  return JsonSerializer.Deserialize<T>(payload,Options) ?? throw new IOException("Invalid JSON");
 }
}
