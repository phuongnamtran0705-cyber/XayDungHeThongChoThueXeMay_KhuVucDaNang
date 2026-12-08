using System.Diagnostics;
using RentMTB.Server.Monitoring;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using RentMTB.Shared;
namespace RentMTB.Server.Network;
public sealed class TcpServer(RequestDispatcher dispatcher, Action<string> log, Action<int> count) : IAsyncDisposable {
 private TcpListener? listener;
 private CancellationTokenSource? stop;
 private Task? acceptTask;
 private readonly ConcurrentDictionary<Guid,TcpClient> clients = new();
 private readonly ConcurrentDictionary<Guid,Task> workers = new();
 public void Start(IPAddress ip,int port) {
  if(listener != null) throw new InvalidOperationException("Already started");
  var l = new TcpListener(ip,port); l.Start(); listener=l; stop=new();
  acceptTask=AcceptAsync(l,stop.Token); log($"Listening {ip}:{port}");
 }
 private async Task AcceptAsync(TcpListener l,CancellationToken ct) {
  try { while(!ct.IsCancellationRequested) {
   var client=await l.AcceptTcpClientAsync(ct); var session=new Session();
   clients[session.Id]=client; count(clients.Count);
   log($"Connected {session.Id} {client.Client.RemoteEndPoint}");
   var worker=HandleAsync(client,session,ct);
   workers[session.Id]=worker;
   _=worker.ContinueWith(t => { workers.TryRemove(session.Id,out _); },
    CancellationToken.None,TaskContinuationOptions.ExecuteSynchronously,TaskScheduler.Default);
  }} catch(Exception ex) { if(!ct.IsCancellationRequested) log("Accept error: "+ex.GetType().Name); }
 }
 private async Task HandleAsync(TcpClient client,Session session,CancellationToken ct) {
  try { using(client) { var stream=client.GetStream(); while(!ct.IsCancellationRequested) {
   var req=await PacketHelper.ReadAsync<Request>(stream,ct);
   if(string.IsNullOrWhiteSpace(req.RequestId) || req.RequestId.Length>128)
    throw new IOException("Invalid request ID");
   if(string.IsNullOrWhiteSpace(req.Action) || req.Action.Length>128 || req.Data.ValueKind==JsonValueKind.Undefined) {
    log($"RECV {session.Id} {NetworkAudit.ActionName(req.Action)} {NetworkAudit.RequestId(req.RequestId)} JSON {NetworkAudit.RequestJson(req)}");
    log($"Invalid request envelope {session.Id}");
    var invalid=PacketHelper.Reply(req,false,"INVALID_REQUEST");
    await PacketHelper.WriteAsync(stream,invalid,ct);
    log($"SEND {NetworkAudit.RequestId(req.RequestId)} False 0 ms JSON {NetworkAudit.ResponseJson(invalid)}");
    continue;
   }
   var action=NetworkAudit.ActionName(req.Action); var requestId=NetworkAudit.RequestId(req.RequestId);
   var sw=Stopwatch.StartNew();
   log($"RECV {session.Id} {action} {requestId} JSON {NetworkAudit.RequestJson(req)}");
   using var audit=DbAudit.Begin(log,requestId);
   Response response;
   try { response=await dispatcher.DispatchAsync(req,session,ct); }
   catch(Exception ex) when(!ct.IsCancellationRequested) { log("Handler error: "+ex.GetType().Name); response=PacketHelper.Reply(req,false,"SERVER_ERROR"); }
   await PacketHelper.WriteAsync(stream,response,ct);
   log($"SEND {requestId} {response.Success} {sw.ElapsedMilliseconds} ms JSON {NetworkAudit.ResponseJson(response)}");
   log($"SESSION {session.Id} {session.UserId?.ToString() ?? "-"} {NetworkAudit.Role(session.Role)}");
   if(!response.Success)log($"WARNING {session.Id} {action} {requestId} Request rejected");
  }}} catch(Exception ex) { if(!ct.IsCancellationRequested && ex is not EndOfStreamException) log("Client ended: "+ex.GetType().Name); }
  finally { clients.TryRemove(session.Id,out _); count(clients.Count); log($"Disconnected {session.Id}"); }
 }
 public async ValueTask DisposeAsync() {
  if(stop==null) return; stop.Cancel(); listener?.Stop();
  if(acceptTask!=null) await acceptTask;
  foreach(var c in clients.Values) c.Dispose();
  await Task.WhenAll(workers.Values.ToArray()); stop.Dispose(); stop=null; listener=null; log("Server stopped");
 }
}
