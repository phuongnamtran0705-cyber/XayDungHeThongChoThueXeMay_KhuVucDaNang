using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using RentMTB.Shared;
using RentMTB.Server.Handlers;

namespace RentMTB.Server.Monitoring;

// Only the diagnostic copy is redacted. The wire protocol remains unchanged.
public static class NetworkAudit
{
    static readonly HashSet<string> Numbers = new(StringComparer.OrdinalIgnoreCase) {
        "vehicleId","categoryId","shopId","bookingId","rentalDays","rentalPrice","depositAmount","deliveryFee","totalAmount","pricePerDay","dailyPrice","categoryCount","rating","limit","page","amount","quantity" };
    static readonly HashSet<string> Fields = new(Numbers,StringComparer.OrdinalIgnoreCase) {
        "requestId","action","data","success","message","email","password","name","phone","address","role","userId","id","status","startAt","endAt","receiveMethod","paymentMethod","quote","serverTime","items","vehicles","description","token","passwordHash","licensePlate","district","model","brand","note","customerId","staffId" };
    static readonly HashSet<string> Values = new(StringComparer.Ordinal) {
        "admin","customer","shop_owner","receptionist","technician","pickup","delivery","cash","transfer","active","inactive","pending","approved","rejected","available","rented","confirmed","cancelled","completed","PONG","INVALID_REQUEST","LOGIN_REQUIRED","FORBIDDEN","SERVER_ERROR","ACTION_NOT_IMPLEMENTED" };
    public static string ActionName(string? s) => s != null && (s is "PING" or "DB_TEST" || AccountHandler.Actions.Contains(s) || VehicleHandler.Actions.Contains(s) || BookingHandler.Actions.Contains(s) || HandoverHandler.Actions.Contains(s)) ? s : "UNKNOWN";
    public static string RequestId(string? s) => Guid.TryParse(s,out var id) ? id.ToString("N") : "hash-"+Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s??"")))[..16];
    public static string Role(string? s) => s is "admin" or "customer" or "shop_owner" or "receptionist" or "technician" ? s : "guest";
    public static string Payload(JsonElement element) {
        try { var json=Clean(element,"data",0)?.ToJsonString() ?? "null"; return json.Length<=3500 ? json : "{\"_preview\":\"payload exceeds log limit\"}"; }
        catch { return "\"[unavailable]\""; }
    }
    static JsonNode? Clean(JsonElement e,string key,int depth) {
        if(key.Equals("password",StringComparison.OrdinalIgnoreCase)||key.Equals("passwordHash",StringComparison.OrdinalIgnoreCase)||key.Equals("token",StringComparison.OrdinalIgnoreCase)||key.Equals("email",StringComparison.OrdinalIgnoreCase)||key.Equals("phone",StringComparison.OrdinalIgnoreCase)||key.Equals("address",StringComparison.OrdinalIgnoreCase)||key.Equals("name",StringComparison.OrdinalIgnoreCase))return JsonValue.Create("[masked]");
        if(depth>5)return JsonValue.Create("[depth limit]");
        if(e.ValueKind==JsonValueKind.Object){var obj=new JsonObject();int i=0;foreach(var p in e.EnumerateObject()){if(i>=20){obj["_more"]=true;break;}i++;var safe=Fields.Contains(p.Name);var name=safe?p.Name:"_field"+i;obj[name]=safe?Clean(p.Value,name,depth+1):JsonValue.Create("[masked]");}return obj;}
        if(e.ValueKind==JsonValueKind.Array){var a=new JsonArray();int i=0;foreach(var v in e.EnumerateArray()){if(i++>=3){a.Add("[more items]");break;}a.Add(Clean(v,key,depth+1));}return a;}
        if(e.ValueKind==JsonValueKind.Null || e.ValueKind==JsonValueKind.Undefined)return null;
        if(e.ValueKind==JsonValueKind.Number && Numbers.Contains(key))return JsonNode.Parse(e.GetRawText());
        if(e.ValueKind is JsonValueKind.True or JsonValueKind.False)return JsonValue.Create(e.GetBoolean());
        if(e.ValueKind==JsonValueKind.String && (key is "role" or "status" or "receiveMethod" or "paymentMethod" or "message") && Values.Contains(e.GetString()!))return JsonValue.Create(e.GetString());
        return JsonValue.Create("[masked]");
    }
    public static string RequestJson(Request r)=>JsonSerializer.Serialize(new {requestId=RequestId(r.RequestId),action=ActionName(r.Action),data=JsonNode.Parse(Payload(r.Data))},PacketHelper.Options);
    public static string ResponseJson(Response r)=>JsonSerializer.Serialize(new {requestId=RequestId(r.RequestId),success=r.Success,message=Values.Contains(r.Message??"")?r.Message:"[masked]",data=JsonNode.Parse(Payload(r.Data))},PacketHelper.Options);
}
