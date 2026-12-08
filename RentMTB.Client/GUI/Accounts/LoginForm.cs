using RentMTB.Client.Network;
using RentMTB.Client.GUI.Main;
using RentMTB.Client.GUI.Common;
namespace RentMTB.Client.GUI.Accounts;
public sealed class LoginForm : Form
{
 public LoginForm(TcpClientService network)
 {
  Text="RentMTB | Đăng nhập"; Width=820; Height=500; StartPosition=FormStartPosition.CenterScreen; FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false;
  BackColor=UiTheme.Canvas; Font=new Font("Segoe UI",10F);
  var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=new Padding(0)};layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,300));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));Controls.Add(layout);
  var brand=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,BackColor=UiTheme.Navy,Padding=new Padding(25,75,15,20),Margin=new Padding(0)};layout.Controls.Add(brand,0,0);
  brand.Controls.Add(new Label{Text="RentMTB",Font=new Font("Segoe UI",24,FontStyle.Bold),ForeColor=Color.White,AutoSize=false,Width=245,Height=56});
  brand.Controls.Add(new Label{Text="THUÊ XE MÁY ĐÀ NẴNG",ForeColor=Color.FromArgb(180,202,218),AutoSize=true});
  brand.Controls.Add(new Label{Text="Một kết nối.\nMọi hành trình.",Font=new Font("Segoe UI",17),ForeColor=Color.White,AutoSize=true,Margin=new Padding(0,40,0,0)});
  var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(34,35,20,20),BackColor=Color.White,Margin=new Padding(0)};layout.Controls.Add(panel,1,0);
  var email=new TextBox{Width=395,PlaceholderText="Nhập email",BorderStyle=BorderStyle.FixedSingle};var password=new TextBox{Width=395,UseSystemPasswordChar=true,PlaceholderText="Nhập mật khẩu",BorderStyle=BorderStyle.FixedSingle};
  var show=new CheckBox{Text="Hiện mật khẩu",AutoSize=true,Margin=new Padding(3,8,0,15)};
  var login=new Button{Text="Đăng nhập",Width=395,Height=45};var register=new Button{Text="Đăng ký khách hàng",Width=395,Height=42};UiTheme.ButtonStyle(login,true);UiTheme.ButtonStyle(register);
  panel.Controls.AddRange([new Label{Text="Chào mừng trở lại",Font=new Font("Segoe UI",22,FontStyle.Bold),ForeColor=UiTheme.Ink,AutoSize=true},new Label{Text="Đăng nhập để tiếp tục sử dụng hệ thống",ForeColor=UiTheme.Muted,AutoSize=true,Margin=new Padding(3,0,0,24)},new Label{Text="Email",AutoSize=true},email,new Label{Text="Mật khẩu",AutoSize=true,Margin=new Padding(3,12,0,3)},password,show,login,register]);AcceptButton=login;
  show.CheckedChanged+=(_,_)=>password.UseSystemPasswordChar=!show.Checked;
  login.Click+=async(_,_)=>{if(string.IsNullOrWhiteSpace(email.Text)||string.IsNullOrWhiteSpace(password.Text)){MessageBox.Show("Vui lòng nhập đầy đủ email và mật khẩu!");return;}panel.Enabled=false;try{var r=await network.SendAsync("LOGIN",new{email=email.Text.Trim(),password=password.Text});if(!r.Success){MessageBox.Show(r.Message);return;}password.Clear();show.Checked=false;Hide();using var main=new MainForm(network,r.Data);main.ShowDialog();await network.SendAsync("LOGOUT");}catch(Exception ex){MessageBox.Show(ex.Message);Close();}finally{if(!IsDisposed){Show();panel.Enabled=true;}}};
  register.Click+=(_,_)=>{using var f=new ActionForm(network,"Đăng ký","REGISTER",[new("name","Họ tên"),new("email","Email"),new("phone","Điện thoại"),new("password","Mật khẩu (ít nhất 8 ký tự)","password")]);f.ShowDialog(this);};
 }
}
