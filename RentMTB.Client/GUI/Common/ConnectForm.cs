using RentMTB.Client.Network;
using RentMTB.Client.GUI.Accounts;
namespace RentMTB.Client.GUI.Common;
public sealed class ConnectForm : Form {
 private readonly TextBox host=new(){Text="127.0.0.1",Width=180};
 private readonly NumericUpDown port=new(){Minimum=1,Maximum=65535,Value=5000};
 private readonly Button connect=new(){Text="Kết nối",AutoSize=true};
 private readonly TcpClientService network=new();
 public ConnectForm(){ Text="RentMTB - Kết nối"; Width=460; Height=230;
  var panel=new FlowLayoutPanel(){Dock=DockStyle.Fill,Padding=new Padding(20)};
  panel.Controls.AddRange([new Label(){Text="Server IP",AutoSize=true},host,new Label(){Text="Port",AutoSize=true},port,connect]); Controls.Add(panel);
  connect.Click+=async(_,_)=>{connect.Enabled=false; try {await network.ConnectAsync(host.Text,(int)port.Value); var r=await network.SendAsync("PING"); if(!r.Success) throw new IOException(r.Message); Hide(); using var main=new LoginForm(network); main.ShowDialog(); }catch(Exception ex){MessageBox.Show(ex.Message);}finally{network.Dispose();Show();connect.Enabled=true;}};
  FormClosed+=(_,_)=>network.Dispose();
 }
}
