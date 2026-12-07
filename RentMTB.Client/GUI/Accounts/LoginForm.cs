using RentMTB.Client.Network;
using RentMTB.Client.GUI.Main;
namespace RentMTB.Client.GUI.Accounts;
public sealed class LoginForm : Form {
 public LoginForm(TcpClientService network){Text="RentMTB - Đăng nhập";Width=500;Height=310;StartPosition=FormStartPosition.CenterScreen;
  var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(20)};
  var email=new TextBox{Width=400};var password=new TextBox{Width=400,UseSystemPasswordChar=true};var login=new Button{Text="Đăng nhập",AutoSize=true};var register=new Button{Text="Đăng ký khách hàng",AutoSize=true};
  panel.Controls.AddRange([new Label{Text="Email",AutoSize=true},email,new Label{Text="Mật khẩu",AutoSize=true},password,login,register]);Controls.Add(panel);AcceptButton=login;
  login.Click+=async(_,_)=>{panel.Enabled=false;try{var r=await network.SendAsync("LOGIN",new{email=email.Text,password=password.Text});if(!r.Success){MessageBox.Show(r.Message);return;}password.Clear();Hide();using var main=new MainForm(network,r.Data);main.ShowDialog();await network.SendAsync("LOGOUT");}catch(Exception ex){MessageBox.Show(ex.Message);Close();}finally{if(!IsDisposed){Show();panel.Enabled=true;}}};
  register.Click+=(_,_)=>{using var f=new ActionForm(network,"Đăng ký", "REGISTER", [new("name","Họ tên"),new("email","Email"),new("phone","Điện thoại"),new("password","Mật khẩu (ít nhất 8 ký tự)","password")]);f.ShowDialog(this);};
 }
}
