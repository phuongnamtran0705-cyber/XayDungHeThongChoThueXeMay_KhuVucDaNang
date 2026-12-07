using System.Text.Json;
using RentMTB.Client.Network;
using RentMTB.Client.GUI.Accounts;
using RentMTB.Client.GUI.Vehicles;
using RentMTB.Client.GUI.Bookings;
namespace RentMTB.Client.GUI.Main;
public sealed class MainForm : Form {
 public MainForm(TcpClientService network,JsonElement account){var role=account.GetProperty("role").GetString();var name=account.GetProperty("name").GetString();Text=$"RentMTB - {name} ({role})";Width=920;Height=550;StartPosition=FormStartPosition.CenterScreen;
  var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(20),AutoScroll=true};Controls.Add(panel);
  var header=new Label{Text=$"Xin chào {name} | Vai trò: {role}",AutoSize=true,Font=new Font("Segoe UI",14)};panel.Controls.Add(header);panel.SetFlowBreak(header,true);
  void ButtonFor(string title,Func<Task> run){var b=new Button{Text=title,Width=205,Height=55};panel.Controls.Add(b);b.Click+=async(_,_)=>{b.Enabled=false;try{await run();}catch(Exception ex){MessageBox.Show(ex.Message);}finally{if(!IsDisposed)b.Enabled=true;}};}
  void Edit(string title,string action,Field[] fields){ButtonFor(title,()=>{using var f=new ActionForm(network,title,action,fields);f.ShowDialog(this);return Task.CompletedTask;});}
  void List(string title,string action){ButtonFor(title,()=>{using var f=new ListForm(network,title,action);f.ShowDialog(this);return Task.CompletedTask;});}
  ButtonFor("Hồ sơ cá nhân",async()=>{var r=await network.SendAsync("GET_PROFILE");if(!r.Success){MessageBox.Show(r.Message);return;}string V(string k)=>r.Data.TryGetProperty(k,out var v)?v.ToString():"";using var f=new ActionForm(network,"Hồ sơ - "+V("email"),"UPDATE_PROFILE",[new("name","Họ tên",Default:V("name")),new("phone","Điện thoại",Default:V("phone")),new("address","Địa chỉ",Default:V("address"))]);f.ShowDialog(this);});
  if(role=="customer"||role=="shop_owner")ButtonFor("Đăng ký cửa hàng",()=>{using var f=new ActionForm(network,"Đăng ký cửa hàng","REGISTER_SHOP",[new("name","Tên cửa hàng"),new("phone","Điện thoại"),new("address","Địa chỉ"),new("district","Khu vực"),new("description","Mô tả")]);if(f.ShowDialog(this)==DialogResult.OK)Close();return Task.CompletedTask;});
  if(role=="shop_owner"||role=="admin"){
   List("Danh sách cửa hàng","GET_SHOPS");List("Danh sách nhân viên","GET_STAFF");
   var fields=new List<Field>{new("name","Họ tên"),new("email","Email"),new("phone","Điện thoại"),new("password","Mật khẩu","password"),new("role","Vị trí",Options:["receptionist","technician"])};if(role=="admin")fields.Insert(0,new("shopId","ID cửa hàng","id"));Edit("Tạo nhân viên","CREATE_STAFF",fields.ToArray());
   Edit("Đổi trạng thái nhân viên","SET_STAFF_STATUS",[new("userId","ID nhân viên","id"),new("status","Trạng thái",Options:["active","inactive"])]);
  }
  if(role=="admin"){List("Danh sách tài khoản","GET_USERS");Edit("Khóa / mở tài khoản","LOCK_USER",[new("userId","ID tài khoản","id"),new("status","Trạng thái",Options:["locked","active"])]);Edit("Duyệt / khóa cửa hàng","APPROVE_SHOP",[new("shopId","ID cửa hàng","id"),new("status","Trạng thái",Options:["approved","rejected","locked"])]);}
  if(role=="customer"||role=="shop_owner"||role=="admin")ButtonFor("Tìm xe",()=>{using var f=new VehicleListForm(network,false);f.ShowDialog(this);return Task.CompletedTask;});
  if(role=="shop_owner")ButtonFor("Quản lý xe",()=>{using var f=new VehicleListForm(network,true);f.ShowDialog(this);return Task.CompletedTask;});
  if(role=="admin"){List("Danh mục xe","GET_CATEGORIES");Edit("Thêm danh mục","SAVE_CATEGORY",[new("name","Tên"),new("slug","Slug"),new("description","Mô tả")]);Edit("Sửa danh mục","SAVE_CATEGORY",[new("id","ID","id"),new("name","Tên"),new("slug","Slug"),new("description","Mô tả")]);Edit("Ẩn / hiện đánh giá","MODERATE_REVIEW",[new("reviewId","ID đánh giá","id"),new("status","Trạng thái",Options:["visible","hidden"])]);}
  if(role=="admin"||role=="shop_owner")List("Quản lý đánh giá","GET_MY_REVIEWS");
  if(role=="customer")Edit("Gửi đánh giá","ADD_REVIEW",[new("bookingId","ID đơn thuê đã hoàn thành","id"),new("rating","Số sao",Options:["1","2","3","4","5"]),new("comment","Nhận xét")]);
  if(role=="customer") {
   ButtonFor("Đặt thuê xe",()=>{using var f=new BookingForm(network);f.ShowDialog(this);return Task.CompletedTask;});
   Edit("Hủy đơn thuê","CANCEL_BOOKING",[new("bookingId","ID đơn thuê","id")]);
  }
  if(role is "customer" or "shop_owner" or "receptionist" or "admin") {List("Danh sách đơn thuê","GET_BOOKINGS");List("Lịch sử thanh toán","GET_PAYMENTS");}
  if(role is "shop_owner" or "receptionist") {
   Edit("Duyệt đơn","CONFIRM_BOOKING",[new("bookingId","ID đơn thuê","id")]);
   Edit("Từ chối đơn","REJECT_BOOKING",[new("bookingId","ID đơn thuê","id")]);
   Edit("Ghi nhận thanh toán demo","RECORD_PAYMENT",[new("bookingId","ID đơn thuê","id"),new("paymentType","Khoản thu",Options:["rental","deposit"]),new("paymentMethod","Phương thức",Options:["cash","bank_transfer","vietqr"]),new("note","Ghi chú")]);
   Edit("Hoàn cọc demo","REFUND_DEPOSIT",[new("bookingId","ID đơn đã hoàn thành","id")]);
  }
  if(role is "customer" or "shop_owner" or "receptionist" or "admin") List("Hợp đồng","GET_CONTRACTS");
  List("Biên bản giao / trả xe","GET_HANDOVERS");
  List("Yêu cầu cứu hộ","GET_RESCUES");
  List("Nhật ký cứu hộ","GET_INCIDENTS");
  if(role is "shop_owner" or "receptionist") {
   Edit("Tạo hợp đồng demo","CREATE_CONTRACT",[new("bookingId","ID đơn thuê","id"),new("terms","Điều khoản thuê xe")]);
   Edit("Phân công giao / trả xe","ASSIGN_HANDOVER",[new("bookingId","ID đơn thuê","id"),new("reportType","Loại",Options:["pickup","return"]),new("technicianId","ID kỹ thuật viên","id")]);
   Edit("Phân công cứu hộ","ASSIGN_RESCUE",[new("rescueId","ID cứu hộ","id"),new("technicianId","ID kỹ thuật viên","id")]);
   Edit("Kết thúc cứu hộ","CLOSE_RESCUE",[new("rescueId","ID cứu hộ","id"),new("status","Trạng thái",Options:["completed","rejected"]),new("fee","Chi phí demo",Default:"0"),new("note","Ghi chú")]);
  }
  if(role is "customer" or "shop_owner" or "receptionist") {
   Edit("Xác nhận hợp đồng demo","SIGN_CONTRACT",[new("bookingId","ID đơn thuê","id"),new("hash","Document hash từ hợp đồng đã xem")]);
   Edit("Xác nhận biên bản","CONFIRM_HANDOVER",[new("bookingId","ID đơn thuê","id"),new("reportType","Loại",Options:["pickup","return"])]);
  }
  if(role=="technician") {
   Edit("Lập biên bản giao / trả xe","CREATE_HANDOVER",[new("bookingId","ID đơn thuê","id"),new("reportType","Loại",Options:["pickup","return"]),new("odometer","Số kilomet"),new("fuel","Nhiên liệu"),new("brake","Phanh",Default:"OK"),new("tire","Lốp",Default:"OK"),new("light","Đèn",Default:"OK"),new("mirror","Gương",Default:"OK"),new("damage","Hư hỏng (để trống nếu không có)"),new("note","Ghi chú")]);
   Edit("Cập nhật cứu hộ","UPDATE_RESCUE",[new("rescueId","ID cứu hộ","id"),new("status","Trạng thái",Options:["accepted","en_route","arrived","done"]),new("note","Ghi chú")]);
  }
  if(role=="customer") Edit("Gửi yêu cầu cứu hộ","CREATE_RESCUE",[new("bookingId","ID đơn đang thuê","id"),new("problem","Loại sự cố"),new("address","Địa chỉ"),new("description","Mô tả")]);
  if(role is "admin" or "shop_owner") panel.Controls.Add(new Button{Text="Thống kê (sau)",Width=205,Height=55,Enabled=false});
  ButtonFor("Đăng xuất",()=>{Close();return Task.CompletedTask;});
 }
}
