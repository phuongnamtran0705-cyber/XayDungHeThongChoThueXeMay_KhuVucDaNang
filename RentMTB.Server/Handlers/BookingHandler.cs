using RentMTB.Server.Monitoring;
using System.Data;
using System.Globalization;
using System.Text.Json;
using MySqlConnector;
using RentMTB.Shared;
using RentMTB.Server.DAL;
using RentMTB.Server.Network;

namespace RentMTB.Server.Handlers;

public sealed class BookingHandler(DbHelper db)
{
    public static readonly HashSet<string> Actions = new(StringComparer.Ordinal)
    { "QUOTE_BOOKING", "CREATE_BOOKING", "GET_BOOKINGS", "CONFIRM_BOOKING", "CANCEL_BOOKING", "REJECT_BOOKING", "GET_PAYMENTS", "RECORD_PAYMENT", "REFUND_DEPOSIT" };

    static string S(JsonElement d, string k, int max = 1000, bool required = true)
    {
        var v = d.ValueKind == JsonValueKind.Object && d.TryGetProperty(k, out var x) && x.ValueKind == JsonValueKind.String ? x.GetString()!.Trim() : "";
        if (v.Length > max || (required && v.Length == 0)) throw new ArgumentException("Du lieu khong hop le: " + k);
        return v;
    }
    static ulong Id(JsonElement d, string k)
    {
        if (d.ValueKind == JsonValueKind.Object && d.TryGetProperty(k, out var x) && ulong.TryParse(x.ToString(), out var id) && id > 0) return id;
        throw new ArgumentException("ID khong hop le: " + k);
    }
    static DateTime Date(JsonElement d, string k)
    {
        if (DateTime.TryParseExact(S(d,k,16), "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)) return dt;
        throw new ArgumentException("Nhap ngay gio yyyy-MM-dd HH:mm");
    }
    static void Require(bool allowed) { if (!allowed) throw new UnauthorizedAccessException(); }
    static MySqlCommand Cmd(MySqlConnection c, MySqlTransaction? tx, string sql, params (string,object?)[] args)
    {
        var cmd = new MySqlCommand(sql,c) { Transaction = tx };
        foreach (var (k,v) in args) cmd.Parameters.AddWithValue(k,v ?? DBNull.Value);
        return cmd;
    }
    static async Task<List<Dictionary<string,object?>>> Rows(MySqlConnection c, MySqlTransaction? tx, CancellationToken ct, string sql, params (string,object?)[] args)
    {
        await using var cmd=Cmd(c,tx,sql,args); await using var r=await DbAudit.Reader(cmd,ct);
        var rows=new List<Dictionary<string,object?>>();
        while(await r.ReadAsync(ct)) { var row=new Dictionary<string,object?>(); for(int i=0;i<r.FieldCount;i++) row[r.GetName(i)]=r.IsDBNull(i)?null:r.GetValue(i); rows.Add(row); }
        return rows;
    }
    static async Task<int> Exec(MySqlConnection c, MySqlTransaction tx, CancellationToken ct, string sql, params (string,object?)[] args)
    { await using var cmd=Cmd(c,tx,sql,args); return await DbAudit.NonQuery(cmd,ct); }
    static decimal Money(Dictionary<string,object?> r,string k)=>Convert.ToDecimal(r[k],CultureInfo.InvariantCulture);
    static DateTime NowVn()=>DateTime.UtcNow.AddHours(7);
    const string Active="('pending','confirmed','delivering','renting','waiting_return','disputed')";
    const string Scope="((@role='customer' AND b.user_id=@uid) OR (@role='shop_owner' AND sh.user_id=@uid) OR (@role='receptionist' AND sh.id=@shop) OR @role='admin')";
    const string Join=" FROM bookings b JOIN vehicles v ON v.id=b.vehicle_id JOIN shops sh ON sh.id=v.shop_id";
    static bool Staff(Session s)=>s.Role is "shop_owner" or "receptionist";
    static (string,object?)[] ScopeArgs(Session s)=>[("@role",s.Role),("@uid",s.UserId),("@shop",s.ShopId)];

    public async Task<Response> HandleAsync(Request req, Session s, CancellationToken ct)
    {
        Response Ok(string m,object? data=null)=>PacketHelper.Reply(req,true,m,data);
        Response Fail(string m)=>PacketHelper.Reply(req,false,m);
        try
        {
            Require(s.UserId.HasValue); var d=req.Data; var uid=s.UserId!.Value;
            await using var c=await db.OpenAsync(ct);
            if(req.Action is "QUOTE_BOOKING" or "CREATE_BOOKING")
            {
                Require(s.Role=="customer"); var vid=Id(d,"vehicleId"); var start=Date(d,"startAt"); var end=Date(d,"endAt");
                if(start<NowVn().AddMinutes(-1)||end<=start||(end-start).TotalDays>30) return Fail("Thoi gian thue phai trong tuong lai, toi da 30 ngay");
                var receive=S(d,"receiveMethod",20); if(receive is not ("pickup" or "delivery")) return Fail("Hinh thuc nhan xe sai");
                var address=S(d,"deliveryAddress",1000,receive=="delivery");
                var method=S(d,"paymentMethod",20); if(method is not ("cash" or "bank_transfer" or "vietqr")) return Fail("Phuong thuc thanh toan sai");
                await using var tx=await c.BeginTransactionAsync(IsolationLevel.ReadCommitted,ct);
                // Serialize every booking creation for the same vehicle.
                var vs=await Rows(c,tx,ct,"SELECT v.price_per_day,v.deposit_amount,v.delivery_fee,v.status,sh.status AS shop_status FROM vehicles v JOIN shops sh ON sh.id=v.shop_id WHERE v.id=@id FOR UPDATE",("@id",vid));
                if(vs.Count!=1||!Equals(vs[0]["status"],"available")||!Equals(vs[0]["shop_status"],"approved")) return Fail("Xe khong san sang");
                var conflicts=await Rows(c,tx,ct,"SELECT id FROM bookings WHERE vehicle_id=@id AND status IN "+Active+" AND start_at<@end AND end_at>@start LIMIT 1",("@id",vid),("@start",start),("@end",end));
                if(conflicts.Count>0) return Fail("Xe da duoc dat trong khoang thoi gian nay");
                var days=(int)Math.Ceiling((end-start).TotalDays); var price=Money(vs[0],"price_per_day"); var rent=price*days; var deposit=Money(vs[0],"deposit_amount"); var delivery=receive=="delivery"?Money(vs[0],"delivery_fee"):0m; var total=rent+deposit+delivery;
                if(total>99999999.99m) return Fail("Tong tien vuot gioi han");
                var quote=new { rentalDays=days, pricePerDay=price, rentalPrice=rent, depositAmount=deposit, deliveryFee=delivery, totalAmount=total };
                if(req.Action=="QUOTE_BOOKING") { await tx.CommitAsync(ct); return Ok("Bao gia tam tinh",quote); }
                var code="BK-"+Guid.NewGuid().ToString("N");
                await using var ins=Cmd(c,tx,"INSERT INTO bookings(booking_code,user_id,vehicle_id,start_at,end_at,rental_days,price_per_day,rental_price,delivery_fee,deposit_amount,total_amount,receive_method,delivery_address,payment_method,note) VALUES(@code,@uid,@vid,@start,@end,@days,@price,@rent,@delivery,@deposit,@total,@receive,@address,@method,@note)",("@code",code),("@uid",uid),("@vid",vid),("@start",start),("@end",end),("@days",days),("@price",price),("@rent",rent),("@delivery",delivery),("@deposit",deposit),("@total",total),("@receive",receive),("@address",receive=="delivery"?address:null),("@method",method),("@note",S(d,"note",1000,false)));
                await DbAudit.NonQuery(ins,ct); var id=ins.LastInsertedId; await tx.CommitAsync(ct);
                return Ok("Da tao don "+code,new { bookingId=id,bookingCode=code,quote });
            }
            Require(s.Role is "customer" or "shop_owner" or "receptionist" or "admin");
            var scope=ScopeArgs(s);
            if(req.Action=="GET_BOOKINGS") return Ok("Don thue",await Rows(c,null,ct,"SELECT b.id,b.booking_code,v.name AS vehicle,b.user_id,sh.id AS shop_id,sh.name AS shop,b.start_at,b.end_at,b.rental_days,b.rental_price,b.delivery_fee,b.deposit_amount,b.total_amount,b.payment_method,b.status"+Join+" WHERE "+Scope+" ORDER BY b.id DESC LIMIT 200",scope));
            if(req.Action=="GET_PAYMENTS") return Ok("Thanh toan",await Rows(c,null,ct,"SELECT p.id,p.booking_id,b.booking_code,p.payment_type,p.payment_method,p.amount,p.status,p.paid_at,p.transaction_code,p.note"+Join+" JOIN payments p ON p.booking_id=b.id WHERE "+Scope+" ORDER BY p.id DESC LIMIT 200",scope));
            var bid=Id(d,"bookingId");
            await using var tr=await c.BeginTransactionAsync(IsolationLevel.ReadCommitted,ct);
            var args=scope.Append(("@bid",(object?)bid)).ToArray();
            var bs=await Rows(c,tr,ct,"SELECT b.*,sh.status AS shop_status"+Join+" WHERE b.id=@bid AND "+Scope+" FOR UPDATE",args);
            if(bs.Count!=1) return Fail("Khong tim thay don thuoc quyen");
            var b=bs[0]; var status=(string)b["status"]!;
            if(Staff(s)&&!Equals(b["shop_status"],"approved")) return Fail("Cua hang chua duoc duyet");
            if(req.Action is "CONFIRM_BOOKING" or "REJECT_BOOKING" or "CANCEL_BOOKING")
            {
                bool cancel=req.Action=="CANCEL_BOOKING";
                Require(cancel?s.Role=="customer":s.Role=="admin");
                if(status!="pending" && !(cancel&&status=="confirmed")) return Fail("Trang thai don khong cho phep");
                if(req.Action=="CONFIRM_BOOKING"&&!Equals(b["shop_status"],"approved")) return Fail("Cua hang chua duoc duyet");
                if(req.Action=="CONFIRM_BOOKING"&&Convert.ToDateTime(b["start_at"])<NowVn()) return Fail("Don da qua gio bat dau");
                if(cancel||req.Action=="REJECT_BOOKING")
                {
                    var paid=await Rows(c,tr,ct,"SELECT id FROM payments WHERE booking_id=@bid AND status='paid' AND payment_type IN ('rental','deposit') LIMIT 1",("@bid",bid));
                    if(paid.Count>0) return Fail("Don da thanh toan; can xu ly hoan tien truoc khi huy");
                }
                var next=cancel?"cancelled":req.Action=="CONFIRM_BOOKING"?"confirmed":"rejected";
                await Exec(c,tr,ct,"UPDATE bookings SET status=@next,confirmed_by=CASE WHEN @next='confirmed' THEN @uid ELSE confirmed_by END WHERE id=@bid",("@next",next),("@uid",uid),("@bid",bid));
                await tr.CommitAsync(ct); return Ok("Da cap nhat: "+next);
            }
            Require(Staff(s));
            if(req.Action=="RECORD_PAYMENT")
            {
                if(status is not ("confirmed" or "delivering" or "renting" or "waiting_return")) return Fail("Don chua du dieu kien thanh toan");
                var kind=S(d,"paymentType",20); if(kind is not ("rental" or "deposit")) return Fail("Loai thanh toan sai");
                var method=S(d,"paymentMethod",20); if(method is not ("cash" or "bank_transfer" or "vietqr")) return Fail("Phuong thuc sai");
                var amount=kind=="rental"?Money(b,"rental_price")+Money(b,"delivery_fee"):Money(b,"deposit_amount");
                if(amount<=0) return Fail("Khong co khoan tien can thu");
                var old=await Rows(c,tr,ct,"SELECT id FROM payments WHERE booking_id=@bid AND payment_type=@kind AND status IN ('paid','refunded')",("@bid",bid),("@kind",kind));
                if(old.Count>0) return Fail("Khoan tien da duoc ghi nhan");
                var code="DEMO-"+Guid.NewGuid().ToString("N");
                await using var pay=Cmd(c,tr,"INSERT INTO payments(booking_id,transaction_code,payment_type,payment_method,amount,status,paid_at,note) VALUES(@bid,@code,@kind,@method,@amount,'paid',NOW(),@note)",("@bid",bid),("@code",code),("@kind",kind),("@method",method),("@amount",amount),("@note","DEMO: nhan vien xac nhan; "+S(d,"note",500,false)));
                await DbAudit.NonQuery(pay,ct);
                if(kind=="deposit") await Exec(c,tr,ct,"INSERT INTO deposit_ledger(booking_id,payment_id,approved_by,entry_type,amount,reason) VALUES(@bid,@pid,@uid,'hold',@amount,'Thu coc demo')",("@bid",bid),("@pid",pay.LastInsertedId),("@uid",uid),("@amount",amount));
                await tr.CommitAsync(ct); return Ok("Da ghi nhan thanh toan demo",new{amount,transactionCode=code});
            }
            if(req.Action=="REFUND_DEPOSIT")
            {
                if(status!="completed") return Fail("Chi hoan coc sau khi hoan thanh tra xe");
                var deposits=await Rows(c,tr,ct,"SELECT id,amount,payment_method FROM payments WHERE booking_id=@bid AND payment_type='deposit' AND status='paid'",("@bid",bid));
                if(deposits.Count!=1) return Fail("Khong co khoan coc hop le de hoan");
                var dep=deposits[0]; var amount=Money(dep,"amount");
                var entries=await Rows(c,tr,ct,"SELECT id FROM deposit_ledger WHERE booking_id=@bid AND entry_type IN ('adjustment','forfeit','refund')",("@bid",bid));
                if(entries.Count>0) return Fail("Coc da dieu chinh/hoan; can doi soat thu cong");
                await using var refund=Cmd(c,tr,"INSERT INTO payments(booking_id,transaction_code,payment_type,payment_method,amount,status,paid_at,note) VALUES(@bid,@code,'refund',@method,@amount,'refunded',NOW(),'Hoan coc demo')",("@bid",bid),("@code","DEMO-"+Guid.NewGuid().ToString("N")),("@method",dep["payment_method"]),("@amount",amount));
                await DbAudit.NonQuery(refund,ct);
                await Exec(c,tr,ct,"INSERT INTO deposit_ledger(booking_id,payment_id,approved_by,entry_type,amount,reason) VALUES(@bid,@pid,@uid,'refund',@amount,'Hoan coc demo')",("@bid",bid),("@pid",refund.LastInsertedId),("@uid",uid),("@amount",amount));
                await Exec(c,tr,ct,"UPDATE payments SET status='refunded' WHERE id=@id",("@id",dep["id"]));
                await tr.CommitAsync(ct); return Ok("Da ghi nhan hoan coc demo",new{amount});
            }
            return Fail("ACTION_NOT_IMPLEMENTED");
        }
        catch(ArgumentException ex){return Fail(ex.Message);}
        catch(UnauthorizedAccessException){return Fail("FORBIDDEN");}
        catch(MySqlException ex) when(ex.Number is 1205 or 1213){return Fail("Giao dich dang ban, vui long tai lai va thu lai");}
        catch(MySqlException){return Fail("Loi co so du lieu; kiem tra log va du lieu truoc khi thu lai");}
    }
}
