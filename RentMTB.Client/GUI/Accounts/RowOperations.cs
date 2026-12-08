using System.Text.Json;
namespace RentMTB.Client.GUI.Accounts;
internal sealed record RowOperation(string Title,string Action,Func<JsonElement,bool> Allowed,Func<JsonElement,Field[]> Fields);
internal static class RowOperations {
 internal static string V(JsonElement r,string k)=>r.ValueKind==JsonValueKind.Object&&r.TryGetProperty(k,out var x)&&x.ValueKind!=JsonValueKind.Null?x.ToString():"";
 internal static List<RowOperation> For(string list,string? role){
  var ops=new List<RowOperation>();bool staff=role is "shop_owner" or "receptionist", customer=role=="customer", admin=role=="admin", tech=role=="technician";
  Field Id(JsonElement r,string key,string label,string column="id")=>new(key,label,"id",Default:V(r,column));
  bool Status(JsonElement r,params string[] states)=>states.Contains(V(r,"status"));
  bool Has(JsonElement r,string key)=>ulong.TryParse(V(r,key),out var n)&&n>0;
  void Add(string title,string action,Func<JsonElement,bool> allowed,Func<JsonElement,Field[]> fields)=>ops.Add(new(title,action,allowed,fields));
  if(list=="GET_BOOKINGS"){
   if(admin){Add("Xác nhận đơn","CONFIRM_BOOKING",r=>Status(r,"pending"),r=>[Id(r,"bookingId","ID đơn")]);Add("Từ chối đơn","REJECT_BOOKING",r=>Status(r,"pending"),r=>[Id(r,"bookingId","ID đơn")]);} if(staff){Add("Ghi nhận thanh toán demo","RECORD_PAYMENT",r=>Status(r,"confirmed","delivering","renting","waiting_return"),r=>[Id(r,"bookingId","ID đơn"),new("rentalInfo","Tiền thuê","display",Default:RentMTB.Client.GUI.Common.GridLabels.Value("rental_price",V(r,"rental_price"))),new("depositInfo","Tiền cọc","display",Default:RentMTB.Client.GUI.Common.GridLabels.Value("deposit_amount",V(r,"deposit_amount"))),new("paymentType","Khoản thu",Options:["rental","deposit"]),new("paymentMethod","Phương thức",Options:["cash","bank_transfer","vietqr"],Default:V(r,"payment_method")),new("note","Ghi chú")]);Add("Tạo hợp đồng demo","CREATE_CONTRACT",r=>Status(r,"confirmed"),r=>[Id(r,"bookingId","ID đơn"),new("terms","Điều khoản thuê xe")]);Add("Phân công giao / trả","ASSIGN_HANDOVER",r=>Status(r,"confirmed","renting"),r=>[Id(r,"bookingId","ID đơn"),new("reportType","Loại",Options:["pickup","return"],Default:Status(r,"renting")?"return":"pickup"),new("shopScope","Cửa hàng","display",Default:V(r,"shop_id")),new("technicianId","ID kỹ thuật viên","id")]);Add("Hoàn cọc demo","REFUND_DEPOSIT",r=>Status(r,"completed"),r=>[Id(r,"bookingId","ID đơn")]);}
   if(customer){Add("Hủy đơn","CANCEL_BOOKING",r=>Status(r,"pending","confirmed"),r=>[Id(r,"bookingId","ID đơn")]);Add("Đánh giá xe","ADD_REVIEW",r=>Status(r,"completed"),r=>[Id(r,"bookingId","ID đơn"),new("rating","Số sao",Options:["1","2","3","4","5"],Default:"5"),new("comment","Nhận xét")]);Add("Gửi yêu cầu cứu hộ","CREATE_RESCUE",r=>Status(r,"renting"),r=>[Id(r,"bookingId","ID đơn"),new("problem","Loại sự cố"),new("address","Địa chỉ"),new("description","Mô tả")]);}
  }
  if(list=="GET_CONTRACTS"&&(staff||customer))Add("Xác nhận hợp đồng demo","SIGN_CONTRACT",r=>Status(r,"awaiting_signatures")&&Has(r,"booking_id"),r=>[Id(r,"bookingId","ID đơn","booking_id"),new("hash","Mã kiểm tra hợp đồng",Default:V(r,"document_hash"))]);
  if(list=="GET_HANDOVERS"){
   if(staff||customer)Add("Xác nhận biên bản","CONFIRM_HANDOVER",r=>Has(r,"report_id")&&((V(r,"report_type")=="pickup"&&Status(r,"confirmed"))||(V(r,"report_type")=="return"&&Status(r,"waiting_return")))&&V(r,customer?"customer_confirmed_at":"shop_confirmed_at")==""&&(V(r,"report_type") is "pickup" or "return"),r=>[Id(r,"bookingId","ID đơn","booking_id"),new("reportType","Loại biên bản",Options:["pickup","return"],Default:V(r,"report_type"))]);
   if(tech)Add("Lập biên bản giao / trả","CREATE_HANDOVER",r=>(Status(r,"confirmed")&&Has(r,"pickup_technician_id")&&V(r,"report_type")!="pickup")||(Status(r,"renting")&&Has(r,"return_technician_id")&&V(r,"report_type")!="return"),r=>[Id(r,"bookingId","ID đơn","booking_id"),new("reportType","Loại",Options:["pickup","return"],Default:Status(r,"renting")?"return":"pickup"),new("odometer","Số kilomet"),new("fuel","Nhiên liệu"),new("brake","Phanh",Default:"OK"),new("tire","Lốp",Default:"OK"),new("light","Đèn",Default:"OK"),new("mirror","Gương",Default:"OK"),new("damage","Hư hỏng"),new("note","Ghi chú")]);
  }
  if(list=="GET_RESCUES"){
   if(staff){Add("Phân công cứu hộ","ASSIGN_RESCUE",r=>Status(r,"pending"),r=>[Id(r,"rescueId","ID cứu hộ"),new("shopScope","Cửa hàng","display",Default:V(r,"shop_id")),new("technicianId","ID kỹ thuật viên","id")]);Add("Kết thúc cứu hộ","CLOSE_RESCUE",r=>Status(r,"resolved","pending"),r=>[Id(r,"rescueId","ID cứu hộ"),new("status","Trạng thái",Options:["completed","rejected"],Default:Status(r,"pending")?"rejected":"completed"),new("fee","Chi phí demo",Default:"0"),new("note","Ghi chú")]);}
   if(tech)Add("Cập nhật cứu hộ","UPDATE_RESCUE",r=>new[]{"assigned","accepted","en_route","arrived"}.Contains(V(r,"assignment_status")),r=>[Id(r,"rescueId","ID cứu hộ"),new("status","Trạng thái",Options:[V(r,"assignment_status") switch{"assigned"=>"accepted","accepted"=>"en_route","en_route"=>"arrived",_=>"done"}]),new("note","Ghi chú")]);
  }
  if(list=="GET_STAFF"&&(admin||role=="shop_owner"))Add("Đổi trạng thái nhân viên","SET_STAFF_STATUS",r=>Has(r,"id"),r=>[Id(r,"userId","ID nhân viên"),new("status","Trạng thái",Options:["active","inactive"],Default:V(r,"employment_status")=="active"?"inactive":"active")]);
  if(list=="GET_USERS"&&admin)Add("Khóa / mở tài khoản","LOCK_USER",r=>V(r,"role")!="admin",r=>[Id(r,"userId","ID tài khoản"),new("status","Trạng thái",Options:["locked","active"],Default:Status(r,"locked")?"active":"locked")]);
  if(list=="GET_SHOPS"&&admin)Add("Duyệt / khóa cửa hàng","APPROVE_SHOP",r=>Has(r,"id"),r=>[Id(r,"shopId","ID cửa hàng"),new("status","Trạng thái",Options:["approved","rejected","locked"])]);
  if(list=="GET_CATEGORIES"&&admin)Add("Sửa danh mục","SAVE_CATEGORY",r=>Has(r,"id"),r=>[Id(r,"id","ID danh mục"),new("name","Tên",Default:V(r,"name")),new("slug","Slug",Default:V(r,"slug")),new("description","Mô tả",Default:V(r,"description"))]);
  if(list=="GET_MY_REVIEWS"&&admin)Add("Ẩn / hiện đánh giá","MODERATE_REVIEW",r=>Has(r,"id"),r=>[Id(r,"reviewId","ID đánh giá"),new("status","Trạng thái",Options:["visible","hidden"],Default:Status(r,"visible")?"hidden":"visible")]);
  return ops;
 }
}
