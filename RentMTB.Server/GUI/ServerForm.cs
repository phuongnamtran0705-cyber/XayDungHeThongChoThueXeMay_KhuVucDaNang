using System.Net;
using System.Drawing;
using System.Windows.Forms;
using MySqlConnector;
using RentMTB.Server.DAL;
using RentMTB.Server.Network;

namespace RentMTB.Server.GUI;

public sealed class ServerForm : Form
{
    static readonly Color Navy=Color.FromArgb(20,38,60), Teal=Color.FromArgb(0,117,121), Bg=Color.FromArgb(241,245,249), Ink=Color.FromArgb(30,49,68), Muted=Color.FromArgb(91,110,130), Red=Color.FromArgb(185,28,28);
    readonly TextBox ip=new(){Text="127.0.0.1"}, host=new(){Text="127.0.0.1"}, user=new(){Text="root"}, password=new(){UseSystemPasswordChar=true};
    readonly NumericUpDown port=new(){Minimum=1,Maximum=65535,Value=5000}, dbPort=new(){Minimum=1,Maximum=65535,Value=3306};
    readonly Button start=new(), stop=new();
    readonly Label status=new(), dbStatus=new(), uptime=new(), online=new(), received=new(), sent=new(), errors=new();
    readonly TabControl tabs=new(){Dock=DockStyle.Fill,SizeMode=TabSizeMode.Fixed,ItemSize=new Size(170,42),DrawMode=TabDrawMode.OwnerDrawFixed};
    readonly DataGridView clients=new(){Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false};
    readonly RichTextBox log=new(){Dock=DockStyle.Fill,ReadOnly=true,WordWrap=false,BackColor=Navy,ForeColor=Color.White,BorderStyle=BorderStyle.None,Font=new Font("Consolas",10)};
    readonly ComboBox filter=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=135};
    readonly TextBox search=new(){Width=230,PlaceholderText="Tìm trong nhật ký..."};
    readonly List<(DateTime Time,string Kind,string Message)> entries=new();
    readonly Dictionary<string,DataGridViewRow> sessions=new(StringComparer.OrdinalIgnoreCase);
    readonly System.Windows.Forms.Timer timer=new(){Interval=1000};
    TcpServer? server;
    bool busy, closing;
    DateTime? started;
    long requestCount,responseCount,errorCount;
    int generation;

    public ServerForm()
    {
        Text="RentMTB | Server Control Center V3"; StartPosition=FormStartPosition.CenterScreen;
        ClientSize=new Size(1100,740); MinimumSize=new Size(900,740); AutoScaleMode=AutoScaleMode.Dpi;
        Font=new Font("Segoe UI",10); BackColor=Bg; ForeColor=Ink;
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(18)};
        root.RowStyles.Add(new RowStyle(SizeType.Absolute,82)); root.RowStyles.Add(new RowStyle(SizeType.Absolute,105));
        root.RowStyles.Add(new RowStyle(SizeType.Percent,100)); root.RowStyles.Add(new RowStyle(SizeType.Absolute,30));
        Controls.Add(root);
        var header=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=2,BackColor=Navy,Padding=new Padding(18,8,18,8),Margin=new Padding(0,0,0,10)};
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,72)); header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,28));
        header.RowStyles.Add(new RowStyle(SizeType.Percent,60)); header.RowStyles.Add(new RowStyle(SizeType.Percent,40));
        header.Controls.Add(LabelOf("RentMTB  /  SERVER CONTROL CENTER",18,Color.White,true),0,0);
        header.Controls.Add(LabelOf("V3   •   TCP SOCKET / JSON   •   MYSQL",10,Color.FromArgb(179,204,224)),0,1);
        StyleLabel(status,"OFFLINE",12,Color.FromArgb(255,190,190),true); status.TextAlign=ContentAlignment.MiddleRight; header.Controls.Add(status,1,0);
        StyleLabel(uptime,"Uptime  00:00:00",10,Color.White); uptime.TextAlign=ContentAlignment.MiddleRight; header.Controls.Add(uptime,1,1);
        root.Controls.Add(header,0,0);
        var metrics=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=4,RowCount=1,Margin=new Padding(0,0,0,12)};
        foreach(var item in new[]{("CLIENT ONLINE",online,Teal),("RECV EVENTS",received,Ink),("SEND EVENTS",sent,Ink),("ERROR / WARNING",errors,Red)})
        { metrics.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,25)); metrics.Controls.Add(Metric(item.Item1,item.Item2,item.Item3)); }
        root.Controls.Add(metrics,0,1);
        tabs.DrawItem+=(_,e)=>{ var selected=e.Index==tabs.SelectedIndex; using var brush=new SolidBrush(selected?Teal:Color.White); e.Graphics.FillRectangle(brush,e.Bounds); TextRenderer.DrawText(e.Graphics,tabs.TabPages[e.Index].Text,Font,e.Bounds,selected?Color.White:Ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix); };
        tabs.TabPages.Add(BuildServerTab()); tabs.TabPages.Add(BuildClientTab()); tabs.TabPages.Add(BuildLogTab()); root.Controls.Add(tabs,0,2);
        root.Controls.Add(LabelOf("RentMTB  •  Network Programming  /  V3   |   Local TCP management console",9,Muted),0,3);
        start.Click+=async(_,_)=>await StartAsync(); stop.Click+=async(_,_)=>await StopAsync();
        timer.Tick+=(_,_)=>uptime.Text="Uptime  "+(started.HasValue?(DateTime.Now-started.Value).ToString(@"d\.hh\:mm\:ss"):"00:00:00"); timer.Start();
        FormClosing+=OnClosing; FormClosed+=(_,_)=>timer.Dispose(); SetState(false,false);
    }
    static Label LabelOf(string text,int size,Color color,bool bold=false){var l=new Label(); StyleLabel(l,text,size,color,bold);return l;}
    static void StyleLabel(Label l,string text,int size,Color color,bool bold=false){l.Text=text;l.Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular);l.ForeColor=color;l.Dock=DockStyle.Fill;l.TextAlign=ContentAlignment.MiddleLeft;l.AutoEllipsis=true;}
    static void ButtonStyle(Button b,string text,Color color){b.Text=text;b.BackColor=color;b.ForeColor=Color.White;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.Font=new Font("Segoe UI",10,FontStyle.Bold);b.Width=155;b.Height=40;b.Cursor=Cursors.Hand;}
    static Control Metric(string title,Label value,Color color){var p=new TableLayoutPanel{Dock=DockStyle.Fill,BackColor=Color.White,Padding=new Padding(14,7,14,7),Margin=new Padding(0,0,8,0),RowCount=2,ColumnCount=1};p.RowStyles.Add(new RowStyle(SizeType.Percent,40));p.RowStyles.Add(new RowStyle(SizeType.Percent,60));p.Controls.Add(LabelOf(title,9,Muted,true),0,0);StyleLabel(value,"0",25,color,true);p.Controls.Add(value,0,1);return p;}
    static TabPage Page(string title)=>new(title){BackColor=Bg,Padding=new Padding(12)};
    TabPage BuildServerTab()
    {
        var page=Page("01  SERVER");
        var body=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,BackColor=Color.White,Padding=new Padding(20),AutoScroll=true};
        body.RowStyles.Add(new RowStyle(SizeType.Absolute,46));body.RowStyles.Add(new RowStyle(SizeType.Absolute,210));body.RowStyles.Add(new RowStyle(SizeType.Absolute,52));body.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        body.Controls.Add(LabelOf("Cấu hình máy chủ  /  Server configuration",16,Ink,true),0,0);
        var fields=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=3};fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));for(int i=0;i<3;i++)fields.RowStyles.Add(new RowStyle(SizeType.Percent,100f/3));
        void Field(string caption,Control c,int col,int row){var panel=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=new Padding(0,0,16,8)};panel.RowStyles.Add(new RowStyle(SizeType.Absolute,25));panel.RowStyles.Add(new RowStyle(SizeType.Percent,100));panel.Controls.Add(LabelOf(caption,10,Muted,true),0,0);c.Dock=DockStyle.Top;c.Font=new Font("Segoe UI",12);panel.Controls.Add(c,0,1);fields.Controls.Add(panel,col,row);}
        Field("Listen IP  /  Địa chỉ lắng nghe",ip,0,0);Field("TCP Port",port,1,0);Field("MySQL Host",host,0,1);Field("MySQL Port",dbPort,1,1);Field("Database User",user,0,2);Field("Database Password",password,1,2);
        body.Controls.Add(fields,0,1);
        var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};ButtonStyle(start,"START SERVER",Teal);ButtonStyle(stop,"STOP SERVER",Red);buttons.Controls.AddRange(new Control[]{start,stop});StyleLabel(dbStatus,"MySQL: chưa kiểm tra",10,Muted,true);dbStatus.Dock=DockStyle.None;dbStatus.Size=new Size(330,42);buttons.Controls.Add(dbStatus);body.Controls.Add(buttons,0,2);
        body.Controls.Add(LabelOf("Database: rentmtb   |   Protocol: TCP / JSON UTF-8\n127.0.0.1: thử nghiệm tại máy.  0.0.0.0: nhận kết nối LAN (mạng tin cậy).",10,Muted),0,3);page.Controls.Add(body);return page;
    }
    TabPage BuildClientTab()
    {
        var p=Page("02  CLIENT");var body=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=3,ColumnCount=1};body.RowStyles.Add(new RowStyle(SizeType.Absolute,42));body.RowStyles.Add(new RowStyle(SizeType.Percent,100));body.RowStyles.Add(new RowStyle(SizeType.Absolute,35));
        body.Controls.Add(LabelOf("Phiên TCP đang kết nối  /  Active sessions",16,Ink,true),0,0);
        clients.BackgroundColor=Color.White;clients.BorderStyle=BorderStyle.None;clients.EnableHeadersVisualStyles=false;clients.ColumnHeadersDefaultCellStyle.BackColor=Navy;clients.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;clients.ColumnHeadersDefaultCellStyle.SelectionBackColor=Navy;clients.ColumnHeadersDefaultCellStyle.SelectionForeColor=Color.White;clients.ColumnHeadersHeight=40;clients.RowTemplate.Height=34;clients.AlternatingRowsDefaultCellStyle.BackColor=Bg;clients.DefaultCellStyle.SelectionBackColor=Teal;clients.DefaultCellStyle.SelectionForeColor=Color.White;
        foreach(var pair in new[]{("id","Session ID"),("endpoint","IP : Port"),("connected","Kết nối lúc"),("action","Action gần nhất")}){int i=clients.Columns.Add(pair.Item1,pair.Item2);clients.Columns[i].SortMode=DataGridViewColumnSortMode.NotSortable;}
        clients.Columns[0].FillWeight=150;clients.Columns[2].FillWeight=70;body.Controls.Add(clients,0,1);body.Controls.Add(LabelOf("Danh sách dựa trên sự kiện Connected / Disconnected hiện có của TCP Server.",9,Muted),0,2);p.Controls.Add(body);return p;
    }
    TabPage BuildLogTab()
    {
        var p=Page("03  LOG & ERROR");var body=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=3,ColumnCount=1};body.RowStyles.Add(new RowStyle(SizeType.Absolute,45));body.RowStyles.Add(new RowStyle(SizeType.Absolute,48));body.RowStyles.Add(new RowStyle(SizeType.Percent,100));body.Controls.Add(LabelOf("Nhật ký hệ thống  /  Live event stream",16,Ink,true),0,0);
        var tools=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};filter.Items.AddRange(new object[]{"ALL","INFO","CLIENT","RECV","SEND","DATABASE","ERROR"});filter.SelectedIndex=0;tools.Controls.Add(filter);tools.Controls.Add(search);var clear=new Button();ButtonStyle(clear,"Xóa hiển thị",Muted);clear.Height=30;clear.Click+=(_,_)=>{entries.Clear();log.Clear();};tools.Controls.Add(clear);body.Controls.Add(tools,0,1);body.Controls.Add(log,0,2);filter.SelectedIndexChanged+=(_,_)=>RefreshLog();search.TextChanged+=(_,_)=>RefreshLog();p.Controls.Add(body);return p;
    }
    void Ui(Action a){if(IsDisposed||Disposing||!IsHandleCreated)return;try{if(InvokeRequired)BeginInvoke((Action)(()=>{if(!IsDisposed&&!Disposing)a();}));else a();}catch(InvalidOperationException){}}
    void Log(string s)=>Ui(()=>Record(s));
    void Record(string s)
    {
        // Existing TCP events are metadata only; detailed payload logging is Task 3.
        string kind=s.StartsWith("RECV ")?"RECV":s.StartsWith("SEND ")?"SEND":s.StartsWith("MySQL")?"DATABASE":s.Contains("error",StringComparison.OrdinalIgnoreCase)||s.StartsWith("Start failed")||s.StartsWith("Client ended")||s.StartsWith("Invalid request")?"ERROR":s.StartsWith("Connected ")||s.StartsWith("Disconnected ")?"CLIENT":"INFO";
        if(kind=="RECV")received.Text=(++requestCount).ToString();if(kind=="SEND")sent.Text=(++responseCount).ToString();if(kind=="ERROR")errors.Text=(++errorCount).ToString();
        var parts=s.Split(' ',StringSplitOptions.RemoveEmptyEntries);
        if(parts.Length>=2&&Guid.TryParse(parts[1],out var id)){
            string key=id.ToString();
            if(parts[0]=="Connected"&&!sessions.ContainsKey(key)){int row=clients.Rows.Add(key,parts.Length>=3?parts[2]:"—",DateTime.Now.ToString("HH:mm:ss"),"—");sessions[key]=clients.Rows[row];}
            else if(parts[0]=="Disconnected"&&sessions.Remove(key,out var row))clients.Rows.Remove(row);
            else if(parts[0]=="RECV"&&parts.Length>=3&&sessions.TryGetValue(key,out var active))active.Cells[3].Value=parts[2];
        }
        // Bound in-memory history; persistent logging belongs to Task 4.
        var entry=(DateTime.Now,kind,s.Replace('\r',' ').Replace('\n',' '));entries.Add(entry);
        if(entries.Count>3000){entries.RemoveRange(0,500);RefreshLog();}else if(Matches(entry))Append(entry);
    }
    bool Matches((DateTime Time,string Kind,string Message) e)=>(filter.SelectedIndex<=0||Equals(filter.SelectedItem,e.Kind))&&(string.IsNullOrWhiteSpace(search.Text)||e.Message.Contains(search.Text,StringComparison.OrdinalIgnoreCase)||e.Kind.Contains(search.Text,StringComparison.OrdinalIgnoreCase));
    void Append((DateTime Time,string Kind,string Message) e){log.SelectionStart=log.TextLength;log.SelectionColor=e.Kind switch{"ERROR"=>Color.FromArgb(255,160,160),"RECV"=>Color.FromArgb(147,197,253),"SEND"=>Color.FromArgb(134,239,172),"DATABASE"=>Color.FromArgb(253,230,138),_=>Color.FromArgb(219,229,239)};var message=e.Message.StartsWith(e.Kind+" ",StringComparison.OrdinalIgnoreCase)?e.Message.Substring(e.Kind.Length+1):e.Message;log.AppendText($"[{e.Time:HH:mm:ss}]  {e.Kind,-9}  {message}{Environment.NewLine}");log.ScrollToCaret();}
    void RefreshLog(){log.Clear();foreach(var e in entries)if(Matches(e))Append(e);}
    void SetState(bool running,bool working){busy=working;start.Enabled=!running&&!working;stop.Enabled=running&&!working;start.BackColor=start.Enabled?Teal:Color.FromArgb(226,232,240);stop.BackColor=stop.Enabled?Red:Color.FromArgb(226,232,240);foreach(var c in new Control[]{ip,port,host,dbPort,user,password})c.Enabled=!running&&!working;status.Text=working?"PROCESSING…":running?"ONLINE":"OFFLINE";status.ForeColor=running?Color.FromArgb(134,239,172):Color.FromArgb(255,190,190);}
    async Task StartAsync()
    {
        if(busy||server!=null)return;
        if(!IPAddress.TryParse(ip.Text.Trim(),out var address)){MessageBox.Show("Listen IP không hợp lệ.");return;}
        SetState(false,true);dbStatus.Text="MySQL: đang kiểm tra...";dbStatus.ForeColor=Muted;
        int run=++generation;
        try{
            var cs=new MySqlConnectionStringBuilder{Server=host.Text.Trim(),Port=(uint)dbPort.Value,UserID=user.Text.Trim(),Password=password.Text,Database="rentmtb",ConnectionTimeout=5};
            var db=new DbHelper(cs.ConnectionString);int n=await db.TestAsync();Log($"MySQL OK; categories={n}");dbStatus.Text="MySQL: kết nối thành công";dbStatus.ForeColor=Teal;
            server=new TcpServer(new RequestDispatcher(db),s=>Ui(()=>{if(run==generation)Record(s);}),count=>Ui(()=>{if(run==generation)online.Text=count.ToString();}));
            server.Start(address,(int)port.Value);started=DateTime.Now;SetState(true,false);
        }catch(Exception ex){if(server!=null){try{await server.DisposeAsync();}catch(Exception cleanup){Log("Cleanup error: "+cleanup.GetType().Name);}}server=null;started=null;generation++;sessions.Clear();clients.Rows.Clear();online.Text="0";dbStatus.Text="MySQL / TCP: kiểm tra cấu hình";dbStatus.ForeColor=Red;Log("Start failed: "+ex.GetType().Name);SetState(false,false);MessageBox.Show("Kiểm tra MySQL, mật khẩu, IP và TCP port.","Không thể khởi động",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }
    async Task StopAsync(){if(busy||server==null)return;SetState(true,true);try{await server.DisposeAsync();}catch(Exception ex){Log("Stop error: "+ex.GetType().Name);}finally{server=null;generation++;started=null;sessions.Clear();clients.Rows.Clear();online.Text="0";dbStatus.Text="MySQL: Server đã dừng";dbStatus.ForeColor=Muted;SetState(false,false);}}
    async void OnClosing(object? sender,FormClosingEventArgs e){if(closing)return;if(busy){e.Cancel=true;return;}if(server!=null){e.Cancel=true;await StopAsync();closing=true;Close();}}
}
