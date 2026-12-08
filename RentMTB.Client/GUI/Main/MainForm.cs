using System.Text.Json;
using RentMTB.Client.GUI.Common;
using RentMTB.Client.Network;
using RentMTB.Client.GUI.Accounts;
using RentMTB.Client.GUI.Vehicles;
using RentMTB.Client.GUI.Bookings;
namespace RentMTB.Client.GUI.Main;
public sealed class MainForm : Form {
 public MainForm(TcpClientService network,JsonElement account){var role=account.GetProperty("role").GetString();var name=account.GetProperty("name").GetString();Text=$"RentMTB | {name}"; Width=1180; Height=760; WindowState=FormWindowState.Maximized; MinimumSize=new Size(900,600); StartPosition=FormStartPosition.CenterScreen;
  BackColor=UiTheme.Canvas; ForeColor=UiTheme.Ink; Font=new Font("Segoe UI",10F);
  string roleName=role switch {"customer"=>"Khách hàng","shop_owner"=>"Chủ cửa hàng","receptionist"=>"Lễ tân","technician"=>"Kỹ thuật viên","admin"=>"Quản trị viên",_=>role??""};
  var shell=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=new Padding(0),Padding=new Padding(0)};
  shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,280));shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));Controls.Add(shell);
  var sidebar=new FlowLayoutPanel{Dock=DockStyle.Fill,BackColor=UiTheme.Navy,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(18),Margin=new Padding(0)};shell.Controls.Add(sidebar,0,0);
  sidebar.Controls.Add(new Label{Text="RentMTB",ForeColor=Color.White,Font=new Font("Segoe UI",19,FontStyle.Bold),AutoSize=false,Width=235,Height=44,UseMnemonic=false});
  sidebar.Controls.Add(new Label{Text="ĐÀ NẴNG  /  MOTOR RENTAL",ForeColor=Color.FromArgb(161,184,205),AutoSize=true,Margin=new Padding(3,0,0,28)});
  var content=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(28),Margin=new Padding(0)};content.RowStyles.Add(new RowStyle(SizeType.Absolute,116));content.RowStyles.Add(new RowStyle(SizeType.Absolute,54));content.RowStyles.Add(new RowStyle(SizeType.Percent,100));shell.Controls.Add(content,1,0);
  var hero=new Panel{Dock=DockStyle.Fill,BackColor=UiTheme.Accent,Padding=new Padding(20),Margin=new Padding(0,0,0,12)};
  hero.Controls.Add(new Label{Text=$"Xin chào, {name}",ForeColor=Color.White,Font=new Font("Segoe UI",22,FontStyle.Bold),AutoEllipsis=true,Dock=DockStyle.Top,Height=45});
  hero.Controls.Add(new Label{Text=$"{roleName}  •  Hệ thống quản lý thuê xe máy",ForeColor=Color.White,Dock=DockStyle.Bottom,Height=25});content.Controls.Add(hero,0,0);
  var heading=new Label{Text="Tổng quan chức năng",Font=new Font("Segoe UI",16,FontStyle.Bold),Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft};content.Controls.Add(heading,0,1);
  var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(0,6,0,0),Margin=new Padding(0)};content.Controls.Add(panel,0,2);
  var entries=new List<(Button Button,string Group)>();
  string Group(string t){t=t.ToLowerInvariant();if(t.Contains("cứu hộ"))return "Cứu hộ";if(t.Contains("hợp đồng",StringComparison.OrdinalIgnoreCase)||t.Contains("biên bản")||t.Contains("Biên bản")||t.Contains("giao / trả"))return "Hợp đồng & giao nhận";if(t.Contains("thanh toán")||t.Contains("cọc")||t.Contains("đơn")||t=="đặt thuê xe")return "Đơn thuê & thanh toán";if(t.Contains("xe")||t.Contains("danh mục")||t.Contains("đánh giá"))return "Xe & đánh giá";return "Tài khoản & cửa hàng";}
  void ButtonFor(string title,Func<Task> run){var b=new Button{Text=title,Width=245,Height=132,Margin=new Padding(0,0,14,14),TextAlign=ContentAlignment.BottomCenter,ImageAlign=ContentAlignment.TopCenter,TextImageRelation=TextImageRelation.ImageAboveText,Padding=new Padding(10,8,10,8),UseMnemonic=false,Font=new Font("Segoe UI",10,FontStyle.Bold)};UiTheme.ButtonStyle(b);b.FlatAppearance.MouseOverBackColor=Color.FromArgb(215,239,239);b.FlatAppearance.MouseDownBackColor=Color.FromArgb(185,222,222);b.Image=FeatureIcons.Create(title);b.Disposed+=(_,_)=>b.Image?.Dispose();b.AccessibleName=title;panel.Controls.Add(b);entries.Add((b,Group(title)));b.Click+=async(_,_)=>{b.Enabled=false;try{await run();}catch(Exception ex){MessageBox.Show(ex.Message);}finally{if(!IsDisposed)b.Enabled=true;}};}
  void Edit(string title,string action,Field[] fields){ButtonFor(title,()=>{string? source=action switch {"CONFIRM_BOOKING" or "REJECT_BOOKING" or "CANCEL_BOOKING" or "RECORD_PAYMENT" or "REFUND_DEPOSIT" or "CREATE_CONTRACT" or "ASSIGN_HANDOVER" or "CREATE_RESCUE" or "ADD_REVIEW"=>"GET_BOOKINGS","SIGN_CONTRACT"=>"GET_CONTRACTS","CREATE_HANDOVER" or "CONFIRM_HANDOVER"=>"GET_HANDOVERS","ASSIGN_RESCUE" or "UPDATE_RESCUE" or "CLOSE_RESCUE"=>"GET_RESCUES","SET_STAFF_STATUS"=>"GET_STAFF","LOCK_USER"=>"GET_USERS","APPROVE_SHOP"=>"GET_SHOPS","MODERATE_REVIEW"=>"GET_MY_REVIEWS","SAVE_CATEGORY" when fields.Any(x=>x.Key=="id")=>"GET_CATEGORIES",_=>null};if(source!=null){using var list=new ListForm(network,title,source,role,action);list.ShowDialog(this);}else{using var f=new ActionForm(network,title,action,fields);f.ShowDialog(this);}return Task.CompletedTask;});}
  void List(string title,string action){ButtonFor(title,()=>{using var f=new ListForm(network,title,action,role);f.ShowDialog(this);return Task.CompletedTask;});}
  ButtonFor("Hồ sơ cá nhân",async()=>{var r=await network.SendAsync("GET_PROFILE");if(!r.Success){MessageBox.Show(r.Message);return;}string V(string k)=>r.Data.TryGetProperty(k,out var v)?v.ToString():"";using var f=new ActionForm(network,"Hồ sơ - "+V("email"),"UPDATE_PROFILE",[new("name","Họ tên",Default:V("name")),new("phone","Điện thoại",Default:V("phone")),new("address","Địa chỉ",Default:V("address"))]);f.ShowDialog(this);});
  if(role=="shop_owner")ButtonFor("Đăng ký cửa hàng",()=>{using var f=new ActionForm(network,"Đăng ký cửa hàng","REGISTER_SHOP",[new("name","Tên cửa hàng"),new("phone","Điện thoại"),new("address","Địa chỉ"),new("district","Khu vực"),new("description","Mô tả")]);f.ShowDialog(this);return Task.CompletedTask;});
  if(role=="shop_owner"||role=="admin"){
   List("Danh sách cửa hàng","GET_SHOPS");List("Danh sách nhân viên","GET_STAFF");
   var fields=new List<Field>{new("name","Họ tên"),new("email","Email"),new("phone","Điện thoại"),new("password","Mật khẩu","password"),new("role","Vị trí",Options:["receptionist","technician"])};fields.Insert(0,new("shopId","Cửa hàng","id"));Edit("Tạo nhân viên","CREATE_STAFF",fields.ToArray());
   Edit("Đổi trạng thái nhân viên","SET_STAFF_STATUS",[new("userId","ID nhân viên","id"),new("status","Trạng thái",Options:["active","inactive"])]);
  }
  if(role=="admin"){List("Danh sách tài khoản","GET_USERS");Edit("Khóa / mở tài khoản","LOCK_USER",[new("userId","ID tài khoản","id"),new("status","Trạng thái",Options:["locked","active"])]);Edit("Duyệt / khóa cửa hàng","APPROVE_SHOP",[new("shopId","ID cửa hàng","id"),new("status","Trạng thái",Options:["approved","rejected","locked"])]);}
  if(role=="customer"||role=="shop_owner"||role=="admin")ButtonFor("Tìm xe",()=>{using var f=new VehicleListForm(network,false,role=="customer");f.ShowDialog(this);return Task.CompletedTask;});
  if(role=="shop_owner")ButtonFor("Quản lý xe",()=>{using var f=new VehicleListForm(network,true);f.ShowDialog(this);return Task.CompletedTask;});
  if(role=="admin"){List("Danh mục xe","GET_CATEGORIES");Edit("Thêm danh mục","SAVE_CATEGORY",[new("name","Tên"),new("slug","Slug"),new("description","Mô tả")]);Edit("Sửa danh mục","SAVE_CATEGORY",[new("id","ID","id"),new("name","Tên"),new("slug","Slug"),new("description","Mô tả")]);Edit("Ẩn / hiện đánh giá","MODERATE_REVIEW",[new("reviewId","ID đánh giá","id"),new("status","Trạng thái",Options:["visible","hidden"])]);}
  if(role=="admin"||role=="shop_owner")List("Quản lý đánh giá","GET_MY_REVIEWS");
  if(role=="customer")Edit("Gửi đánh giá","ADD_REVIEW",[new("bookingId","ID đơn thuê đã hoàn thành","id"),new("rating","Số sao",Options:["1","2","3","4","5"]),new("comment","Nhận xét")]);
  if(role=="customer") {
   ButtonFor("Đặt thuê xe",()=>{using var f=new VehicleListForm(network,false,true);f.ShowDialog(this);return Task.CompletedTask;});
   Edit("Hủy đơn thuê","CANCEL_BOOKING",[new("bookingId","ID đơn thuê","id")]);
  }
  if(role is "customer" or "shop_owner" or "receptionist" or "admin") {List("Danh sách đơn thuê","GET_BOOKINGS");List("Lịch sử thanh toán","GET_PAYMENTS");}
  if(role=="admin") {
   Edit("Duyệt đơn","CONFIRM_BOOKING",[new("bookingId","ID đơn thuê","id")]);
   Edit("Từ chối đơn","REJECT_BOOKING",[new("bookingId","ID đơn thuê","id")]);
  }
  if(role is "shop_owner" or "receptionist") {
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
  void Filter(string group){heading.UseMnemonic=false;heading.Text=group=="Tất cả"?"Tổng quan chức năng":group;panel.SuspendLayout();foreach(var e in entries)e.Button.Visible=group=="Tất cả"||e.Group==group;panel.ResumeLayout();}
  foreach(var group in new[]{"Tất cả"}.Concat(entries.Select(e=>e.Group).Distinct())){var nav=new Button{Text=group,UseMnemonic=false,Width=235,Height=58,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(8,0,4,0),Margin=new Padding(0,0,0,7)};UiTheme.ButtonStyle(nav,true);nav.BackColor=Color.FromArgb(35,57,80);sidebar.Controls.Add(nav);nav.Click+=(_,_)=>Filter(group);}
  var logout=new Button{Text="Đăng xuất",Width=235,Height=44,Margin=new Padding(0,30,0,0)};UiTheme.ButtonStyle(logout,true);sidebar.Controls.Add(logout);logout.Click+=(_,_)=>Close();
 }
}
