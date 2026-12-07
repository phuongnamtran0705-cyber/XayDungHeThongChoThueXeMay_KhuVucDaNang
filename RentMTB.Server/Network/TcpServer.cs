using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using RentMTB.Shared;
namespace RentMTB.Server.Network;
public sealed class TcpServer(RequestDispatcher dispatcher, Action<string> log, Action<int> count) : IAsyncDisposable {
 private TcpListener? listener;
 private CancellationTokenSource? stop;
 private Task? acceptTask;
 private readonly ConcurrentDictionary<Guid,TcpClient> clients = new();
 private readonly ConcurrentBag<Task> workers = new();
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
   workers.Add(HandleAsync(client,session,ct));
  }} catch(Exception ex) { if(!ct.IsCancellationRequested) log("Accept error: "+ex.GetType().Name); }
 }
 private async Task HandleAsync(TcpClient client,Session session,CancellationToken ct) {
  try { using(client) { var stream=client.GetStream(); while(!ct.IsCancellationRequested) {
   var req=await PacketHelper.ReadAsync<Request>(stream,ct);
   log($"RECV {session.Id} {req.Action} {req.RequestId}");
   Response response;
   try { response=await dispatcher.DispatchAsync(req,session,ct); }
   catch(Exception ex) when(!ct.IsCancellationRequested) { log("Handler error: "+ex.GetType().Name); response=PacketHelper.Reply(req,false,"SERVER_ERROR"); }
   await PacketHelper.WriteAsync(stream,response,ct); log($"SEND {req.RequestId} {response.Success}");
  }}} catch(Exception ex) { if(!ct.IsCancellationRequested && ex is not EndOfStreamException) log("Client ended: "+ex.GetType().Name); }
  finally { clients.TryRemove(session.Id,out _); count(clients.Count); log($"Disconnected {session.Id}"); }
 }
 public async ValueTask DisposeAsync() {
  if(stop==null) return; stop.Cancel(); listener?.Stop();
  if(acceptTask!=null) await acceptTask;
  foreach(var c in clients.Values) c.Dispose();
  await Task.WhenAll(workers.ToArray()); stop.Dispose(); stop=null; listener=null; log("Server stopped");
 }
}
