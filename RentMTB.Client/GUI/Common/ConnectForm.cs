using RentMTB.Client.Network;
using RentMTB.Client.GUI.Accounts;
namespace RentMTB.Client.GUI.Common;
public sealed class ConnectForm : Form {
 private readonly TextBox host=new(){Text="127.0.0.1",Width=400};
 private readonly NumericUpDown port=new(){Minimum=1,Maximum=65535,Value=5000,Width=400};
 private readonly Button connect=new(){Text="Kết nối",Width=400,Height=42};
 private readonly TcpClientService network=new();
 public ConnectForm(){ Text="RentMTB - Kết nối"; Width=520; Height=350; StartPosition=FormStartPosition.CenterScreen;
  var panel=new FlowLayoutPanel(){Dock=DockStyle.Fill,Padding=new Padding(30),FlowDirection=FlowDirection.TopDown,WrapContents=false};
  panel.Controls.Add(new Label{Text="RentMTB | Kết nối hệ thống",Font=new Font("Segoe UI",18,FontStyle.Bold),AutoSize=true,Margin=new Padding(0,0,0,20)}); panel.Controls.AddRange([new Label(){Text="Server IP",AutoSize=true},host,new Label(){Text="Port",AutoSize=true},port,connect]); Controls.Add(panel); UiTheme.Apply(this); StartPosition=FormStartPosition.CenterScreen;
  connect.Click+=async(_,_)=>{connect.Enabled=false; try {await network.ConnectAsync(host.Text,(int)port.Value); var r=await network.SendAsync("PING"); if(!r.Success) throw new IOException(r.Message); Hide(); using var main=new LoginForm(network); main.ShowDialog(); }catch(Exception ex){MessageBox.Show(ex.Message);}finally{network.Dispose();Show();connect.Enabled=true;}};
  FormClosed+=(_,_)=>network.Dispose();
 }
}
