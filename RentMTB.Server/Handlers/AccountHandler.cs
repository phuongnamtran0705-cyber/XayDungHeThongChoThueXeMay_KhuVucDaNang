using RentMTB.Server.Monitoring;
using System.Text.Json;
using MySqlConnector;
using RentMTB.Shared;
using RentMTB.Server.DAL;
using RentMTB.Server.BLL;
using RentMTB.Server.Network;
namespace RentMTB.Server.Handlers;
public sealed class AccountHandler(DbHelper db) {
 public static readonly HashSet<string> Actions=new(StringComparer.Ordinal){"REGISTER","LOGIN","LOGOUT","GET_PROFILE","UPDATE_PROFILE","REGISTER_SHOP","GET_SHOPS","APPROVE_SHOP","CREATE_STAFF","GET_STAFF","SET_STAFF_STATUS","GET_USERS","LOCK_USER"};
 const string IdentitySql="SELECT u.id,u.name,u.email,u.role,u.password,u.status,p.shop_id AS shop_id FROM users u LEFT JOIN staff_profiles p ON p.user_id=u.id WHERE u.status='active' AND (u.role NOT IN ('receptionist','technician') OR (p.employment_status='active' AND p.position=u.role AND EXISTS(SELECT 1 FROM shops x WHERE x.id=p.shop_id AND x.status='approved')))";
 static string Str(JsonElement d,string key,int max=255,bool required=true,bool trim=true){string s=d.ValueKind==JsonValueKind.Object && d.TryGetProperty(key,out var x)&&x.ValueKind==JsonValueKind.String?x.GetString()!:""; if(trim)s=s.Trim(); if((required&&s.Length==0)||s.Length>max)throw new ArgumentException("Du lieu khong hop le: "+key);return s;}
 static ulong Id(JsonElement d,string key){if(d.ValueKind==JsonValueKind.Object&&d.TryGetProperty(key,out var x)&&x.TryGetUInt64(out var n)&&n>0)return n;throw new ArgumentException("ID khong hop le: "+key);}
 static string Email(JsonElement d){var s=Str(d,"email").ToLowerInvariant(); if(!System.Net.Mail.MailAddress.TryCreate(s,out var a)||a.Address!=s)throw new ArgumentException("Email khong hop le"); return s;}
static string Pass(JsonElement d)
{
    var s = Str(d, "password", 128, true, false);

    if (s.Length < 8)
        throw new ArgumentException(
            "Mat khau toi thieu 8 ky tu");

    return s;
}

static string Phone(JsonElement d, bool required = false)
{
    var phone = Str(d, "phone", 20, required);

    if (phone.Length > 0 &&
        (phone.Length < 10 ||
         phone.Length > 11 ||
         !phone.All(c => c >= '0' && c <= '9')))
    {
        throw new ArgumentException(
            "So dien thoai phai co 10 hoac 11 chu so");
    }

    return phone;
}
 static MySqlCommand Cmd(MySqlConnection c,string sql,params (string,object?)[] args){var cmd=new MySqlCommand(sql,c);foreach(var (k,v) in args)cmd.Parameters.AddWithValue(k,v??DBNull.Value);return cmd;}
 static async Task<int> Exec(MySqlConnection c,string sql,CancellationToken ct,params (string,object?)[] args){await using var cmd=Cmd(c,sql,args);return await DbAudit.NonQuery(cmd,ct);}
 static async Task<List<Dictionary<string,object?>>> Rows(MySqlConnection c,string sql,CancellationToken ct,params (string,object?)[] args){await using var cmd=Cmd(c,sql,args);await using var r=await DbAudit.Reader(cmd,ct);var list=new List<Dictionary<string,object?>>();while(await r.ReadAsync(ct)){var row=new Dictionary<string,object?>();for(int i=0;i<r.FieldCount;i++)row[r.GetName(i)]=r.IsDBNull(i)?null:r.GetValue(i);list.Add(row);}return list;}
 static ulong? Shop(Dictionary<string,object?> r)=>r["shop_id"] is null?null:Convert.ToUInt64(r["shop_id"]);
 static void Require(Session s,params string[] roles){if(!s.UserId.HasValue||!roles.Contains(s.Role??""))throw new UnauthorizedAccessException();}
 public async Task<bool> RefreshAsync(Session s,CancellationToken ct){if(!s.UserId.HasValue)return false;await using var c=await db.OpenAsync(ct);var rows=await Rows(c,IdentitySql+" AND u.id=@id",ct,("@id",s.UserId.Value));if(rows.Count!=1){s.Logout();return false;}var r=rows[0];s.Authenticate(Convert.ToUInt64(r["id"]),(string)r["role"]!,Shop(r));return true;}
 public async Task<Response> HandleAsync(Request req,Session s,CancellationToken ct){Response Ok(string msg,object? data=null)=>PacketHelper.Reply(req,true,msg,data);Response Fail(string msg)=>PacketHelper.Reply(req,false,msg);var d=req.Data;
  try {
   if(req.Action=="LOGOUT"){s.Logout();return Ok("Da dang xuat");}
   await using var c=await db.OpenAsync(ct);
   if(req.Action=="LOGIN") {s.Logout();var rows=await Rows(c,IdentitySql+" AND u.email=@email",ct,("@email",Email(d)));var pw=Str(d,"password",128,true,false);if(rows.Count!=1||!PasswordHasher.Verify(pw,(string)rows[0]["password"]!))return Fail("Email/mat khau sai hoac tai khoan bi khoa");var r=rows[0];s.Authenticate(Convert.ToUInt64(r["id"]),(string)r["role"]!,Shop(r));return Ok("Dang nhap thanh cong",new{userId=s.UserId,name=r["name"],email=r["email"],role=s.Role,shopId=s.ShopId});}
   if(req.Action=="REGISTER"){await Exec(c,"INSERT INTO users(name,email,password,phone,role) VALUES(@name,@email,@pw,@phone,'customer')",ct,("@name",Str(d,"name")),("@email",Email(d)),("@pw",PasswordHasher.Hash(Pass(d))),("@phone",Phone(d)));return Ok("Dang ky thanh cong");}
   if(!s.UserId.HasValue)return Fail("LOGIN_REQUIRED");
   var uid=s.UserId.Value;
   switch(req.Action){
    case "GET_PROFILE":return Ok("Ho so",(await Rows(c,"SELECT id,name,email,phone,address,role,status FROM users WHERE id=@id",ct,("@id",uid))).Single());
    case "UPDATE_PROFILE":await Exec(c,"UPDATE users SET name=@name,phone=@phone,address=@address WHERE id=@id",ct,("@name",Str(d,"name")),("@phone",Str(d,"phone",20,false)),("@address",Str(d,"address",1000,false)),("@id",uid));return Ok("Da cap nhat ho so");
    case "REGISTER_SHOP":{
     Require(s,"shop_owner");
     await using var tx=await c.BeginTransactionAsync(ct);
     await using var insert=Cmd(c,"INSERT INTO shops(user_id,name,phone,address,district,description) VALUES(@id,@name,@phone,@address,@district,@description)",( "@id",uid),("@name",Str(d,"name")),("@phone",Phone(d,true)),("@address",Str(d,"address",1000)),("@district",Str(d,"district",100)),("@description",Str(d,"description",2000,false)));insert.Transaction=tx;await DbAudit.NonQuery(insert,ct);
     await tx.CommitAsync(ct);return Ok("Da gui dang ky cua hang, cho Admin duyet.");}
    case "GET_SHOPS":{Require(s,"admin","shop_owner");return Ok("Cua hang",await Rows(c,"SELECT id,user_id,name,phone,address,district,status FROM shops WHERE (@admin=1 OR user_id=@id) ORDER BY id LIMIT 500",ct,("@admin",s.Role=="admin"),("@id",uid)));}
    case "APPROVE_SHOP":{Require(s,"admin");var status=Str(d,"status",20);if(!new[]{"approved","rejected","locked"}.Contains(status))return Fail("Trang thai sai");var n=await Exec(c,"UPDATE shops SET status=@status WHERE id=@id",ct,("@status",status),("@id",Id(d,"shopId")));return n>0?Ok("Da cap nhat cua hang"):Fail("Khong tim thay cua hang");}
    case "CREATE_STAFF":{
     Require(s,"shop_owner","admin");var shop=Id(d,"shopId");var role=Str(d,"role",20);if(role!="receptionist"&&role!="technician")return Fail("Vai tro sai");
     await using var tx=await c.BeginTransactionAsync(ct);await using var check=Cmd(c,"SELECT id FROM shops WHERE id=@id AND status='approved' AND (@admin=1 OR user_id=@uid) FOR UPDATE",("@id",shop),("@admin",s.Role=="admin"),("@uid",uid));check.Transaction=tx;if(await DbAudit.Scalar(check,ct)==null)return Fail("Cua hang chua duoc duyet");
     await using var u=Cmd(c,"INSERT INTO users(name,email,password,phone,role) VALUES(@name,@email,@pw,@phone,@role)",( "@name",Str(d,"name")),("@email",Email(d)),("@pw",PasswordHasher.Hash(Pass(d))),("@phone",Str(d,"phone",20,false)),("@role",role));u.Transaction=tx;await DbAudit.NonQuery(u,ct);
     await using var p=Cmd(c,"INSERT INTO staff_profiles(user_id,shop_id,position,hired_at) VALUES(@uid,@shop,@role,CURDATE())",("@uid",u.LastInsertedId),("@shop",shop),("@role",role));p.Transaction=tx;await DbAudit.NonQuery(p,ct);await tx.CommitAsync(ct);return Ok("Da tao nhan vien");}
    case "GET_STAFF":{Require(s,"shop_owner","admin");return Ok("Nhan vien",await Rows(c,"SELECT u.id,u.name,u.email,u.phone,p.shop_id,sh.name AS shop,p.position,p.employment_status,u.status FROM staff_profiles p JOIN users u ON u.id=p.user_id JOIN shops sh ON sh.id=p.shop_id WHERE (@admin=1 OR sh.user_id=@uid) ORDER BY u.id LIMIT 500",ct,("@admin",s.Role=="admin"),("@uid",uid)));}
    case "SET_STAFF_STATUS":{Require(s,"shop_owner","admin");var status=Str(d,"status",20);if(status!="active"&&status!="inactive")return Fail("Trang thai sai");var n=await Exec(c,"UPDATE staff_profiles p JOIN shops sh ON sh.id=p.shop_id SET p.employment_status=@status WHERE p.user_id=@id AND (@admin=1 OR sh.user_id=@uid)",ct,("@status",status),("@id",Id(d,"userId")),("@admin",s.Role=="admin"),("@uid",uid));return n>0?Ok("Da cap nhat nhan vien"):Fail("Khong tim thay nhan vien thuoc quyen");}
    case "GET_USERS":Require(s,"admin");return Ok("Tai khoan",await Rows(c,"SELECT id,name,email,phone,role,status FROM users ORDER BY id LIMIT 500",ct));
    case "LOCK_USER":{Require(s,"admin");var id=Id(d,"userId");var status=Str(d,"status",20);if(id==uid||!new[]{"active","locked"}.Contains(status))return Fail("Khong the thay doi tai khoan nay");var n=await Exec(c,"UPDATE users SET status=@status WHERE id=@id AND role<>'admin'",ct,("@status",status),("@id",id));return n>0?Ok("Da cap nhat tai khoan"):Fail("Khong tim thay tai khoan hop le");}
    default:return Fail("ACTION_NOT_IMPLEMENTED");
   }
  }catch(ArgumentException ex){return Fail(ex.Message);}catch(UnauthorizedAccessException){return Fail("FORBIDDEN");}catch(MySqlException ex) when(ex.Number==1062){return Fail("Email hoac cua hang da ton tai");}
 }
}
