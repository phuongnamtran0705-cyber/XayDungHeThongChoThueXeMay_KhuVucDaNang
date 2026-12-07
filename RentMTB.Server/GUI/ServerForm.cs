using System.Net;
using MySqlConnector;
using RentMTB.Server.DAL;
using RentMTB.Server.Network;
namespace RentMTB.Server.GUI;
public sealed class ServerForm : Form {
 private readonly TextBox ip=new(){Text="127.0.0.1",Width=130}, host=new(){Text="127.0.0.1",Width=130}, user=new(){Text="root",Width=100}, password=new(){UseSystemPasswordChar=true,Width=130};
 private readonly NumericUpDown port=new(){Minimum=1,Maximum=65535,Value=5000,Width=80}, dbPort=new(){Minimum=1,Maximum=65535,Value=3306,Width=80};
 private readonly Button start=new(){Text="Start Server",AutoSize=true}, stop=new(){Text="Stop Server",Enabled=false,AutoSize=true};
 private readonly Label online=new(){Text="Clients: 0",AutoSize=true};
 private readonly TextBox log=new(){Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill};
 private TcpServer? server;
 public ServerForm() {
  Text="RentMTB Server"; Width=850; Height=550;
  var top=new FlowLayoutPanel(){Dock=DockStyle.Top,Height=140,Padding=new Padding(10),AutoScroll=true};
  void Add(string label,Control c) { top.Controls.Add(new Label(){Text=label,AutoSize=true,Margin=new Padding(5,8,0,0)}); top.Controls.Add(c); }
  Add("Listen IP",ip); Add("TCP Port",port); Add("DB Host",host); Add("DB Port",dbPort); Add("DB User",user); Add("DB Password",password);
  top.Controls.Add(start); top.Controls.Add(stop); top.Controls.Add(online); Controls.Add(log); Controls.Add(top);
  start.Click+=async(_,_)=>await StartAsync(); stop.Click+=async(_,_)=>await StopAsync();
  FormClosing+=async(_,e)=>{ if(server!=null){e.Cancel=true; await StopAsync(); Close();} };
 }
 private void Ui(Action a){ if(IsDisposed || !IsHandleCreated)return; if(InvokeRequired) BeginInvoke(a); else a(); }
    private void Log(string s) => Ui(() =>
        log.AppendText($"[{DateTime.Now:HH:mm:ss}] {s}\r\n"));
    private async Task StartAsync(){ start.Enabled=false; try {
  var cs=new MySqlConnectionStringBuilder{Server=host.Text,Port=(uint)dbPort.Value,UserID=user.Text,Password=password.Text,Database="rentmtb",ConnectionTimeout=5};
  var db=new DbHelper(cs.ConnectionString); int n=await db.TestAsync(); Log($"MySQL OK; categories={n}");
  server=new TcpServer(new RequestDispatcher(db),Log,clientCount=>Ui(()=>online.Text=$"Clients: {clientCount}"));
  server.Start(IPAddress.Parse(ip.Text),(int)port.Value); stop.Enabled=true;
 } catch(Exception ex){ if(server!=null) await server.DisposeAsync(); server=null; Log("Start failed: "+ex.GetType().Name); MessageBox.Show("Check database credentials, schema, IP and port."); start.Enabled=true; } }
 private async Task StopAsync(){ stop.Enabled=false; if(server!=null) await server.DisposeAsync(); server=null; start.Enabled=true; }
}
