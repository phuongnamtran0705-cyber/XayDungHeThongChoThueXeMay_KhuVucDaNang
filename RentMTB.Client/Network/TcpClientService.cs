using System.Net.Sockets;
using RentMTB.Shared;
namespace RentMTB.Client.Network;
public sealed class TcpClientService : IDisposable {
 private TcpClient? client;
 private readonly SemaphoreSlim gate=new(1,1);
 public async Task ConnectAsync(string host,int port) {
  Dispose(); var c=new TcpClient(); using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(10));
  try { await c.ConnectAsync(host,port,timeout.Token); client=c; } catch { c.Dispose(); throw; }
 }
 public async Task<Response> SendAsync(string action,object? data=null) {
  await gate.WaitAsync();
  try { using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(15));
   var stream=(client ?? throw new IOException("Not connected")).GetStream();
   var req=PacketHelper.Make(action,data); await PacketHelper.WriteAsync(stream,req,timeout.Token);
   var res=await PacketHelper.ReadAsync<Response>(stream,timeout.Token);
   if(res.RequestId!=req.RequestId) throw new IOException("Request ID mismatch"); return res;
  } catch { Dispose(); throw; } finally { gate.Release(); }
 }
 public void Dispose() { client?.Dispose(); client=null; }
}
