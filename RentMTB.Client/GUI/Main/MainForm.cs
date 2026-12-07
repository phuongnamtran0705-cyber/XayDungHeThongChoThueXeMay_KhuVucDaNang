using RentMTB.Client.Network;
namespace RentMTB.Client.GUI.Main;
public sealed class MainForm : Form {
 private readonly TcpClientService network;
 private readonly TextBox result=new(){Multiline=true,ReadOnly=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical};
 public MainForm(TcpClientService network){this.network=network; Text="RentMTB - Core test (chưa đăng nhập)";Width=850;Height=500;
  var top=new FlowLayoutPanel(){Dock=DockStyle.Top,Height=60,Padding=new Padding(8)};
  foreach(var action in new[]{"PING","DB_TEST"}) {var button=new Button(){Text=action,AutoSize=true};button.Click+=async(_,_)=>{button.Enabled=false;try{var r=await network.SendAsync(action);result.AppendText($"{r.Message}: {r.Data}{Environment.NewLine}");}catch(Exception ex){MessageBox.Show(ex.Message);}finally{button.Enabled=true;}};top.Controls.Add(button);}
  var menu=new MenuStrip(); foreach(var role in new[]{"customer","receptionist","technician","shop_owner","admin"}) menu.Items.Add(new ToolStripMenuItem(role){Enabled=false});
  Controls.Add(result);Controls.Add(top);Controls.Add(menu);MainMenuStrip=menu;
 }
}
