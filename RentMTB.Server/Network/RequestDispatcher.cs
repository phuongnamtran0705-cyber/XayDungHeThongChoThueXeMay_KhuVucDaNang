using RentMTB.Shared;
using RentMTB.Server.DAL;
using RentMTB.Server.Handlers;
namespace RentMTB.Server.Network;
public sealed class RequestDispatcher(DbHelper db) {
 readonly AccountHandler accounts=new(db);
 readonly VehicleHandler vehicles=new(db);
 readonly BookingHandler bookings=new(db);
 readonly HandoverHandler handovers=new(db);
 public async Task<Response> DispatchAsync(Request req,Session session,CancellationToken ct){
  if(req.Action=="PING")return PacketHelper.Reply(req,true,"PONG",new{serverTime=DateTimeOffset.UtcNow});
  if(req.Action=="DB_TEST")return PacketHelper.Reply(req,true,"Database OK",new{categoryCount=await db.TestAsync(ct)});
  if(req.Action is not ("REGISTER" or "LOGIN" or "LOGOUT") && !await accounts.RefreshAsync(session,ct))return PacketHelper.Reply(req,false,"LOGIN_REQUIRED");
  if(AccountHandler.Actions.Contains(req.Action))return await accounts.HandleAsync(req,session,ct);
  if(VehicleHandler.Actions.Contains(req.Action))return await vehicles.HandleAsync(req,session,ct);
  if(BookingHandler.Actions.Contains(req.Action))return await bookings.HandleAsync(req,session,ct);
  if(HandoverHandler.Actions.Contains(req.Action))return await handovers.HandleAsync(req,session,ct);
  // Future handlers: use session.UserId, Role, ShopId; verify shop ownership and state.
  return PacketHelper.Reply(req,false,"ACTION_NOT_IMPLEMENTED");
 }
}
