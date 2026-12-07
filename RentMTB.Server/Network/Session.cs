namespace RentMTB.Server.Network;
public sealed class Session {
 public Guid Id {get;} = Guid.NewGuid();
 public ulong? UserId {get; private set;}
 public string? Role {get; private set;}
 public ulong? ShopId {get; private set;}
 public void Authenticate(ulong id, string role, ulong? shopId) { UserId=id; Role=role; ShopId=shopId; }
 public void Logout() { UserId=null; Role=null; ShopId=null; }
}
