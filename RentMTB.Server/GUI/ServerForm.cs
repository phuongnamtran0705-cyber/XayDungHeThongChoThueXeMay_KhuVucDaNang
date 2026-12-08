using System.Net;
using System.Drawing;
using System.Windows.Forms;
using MySqlConnector;
using RentMTB.Server.DAL;
using RentMTB.Server.Network;
using RentMTB.Server.Monitoring;
using System.IO;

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
    readonly RichTextBox log=new(){Dock=DockStyle.Fill,ReadOnly=true,WordWrap=true,BackColor=Navy,ForeColor=Color.White,BorderStyle=BorderStyle.None,Font=new Font("Consolas",10)};
    readonly RichTextBox sqlLog=NewLog(), errorLog=NewLog();
    readonly RichTextBox requestDetail=NewLog(), sqlDetail=NewLog(), responseDetail=NewLog();
    readonly DataGridView history=new(){Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false};
    readonly TabControl logTabs=new(){Dock=DockStyle.Fill,SizeMode=TabSizeMode.Fixed,ItemSize=new Size(180,34),DrawMode=TabDrawMode.OwnerDrawFixed};
    bool rebuilding;
    readonly Label storageStatus=new(){AutoSize=true,ForeColor=Muted,Text="Lưu nhật ký: đang kiểm tra"};
    static RichTextBox NewLog()=>new(){Dock=DockStyle.Fill,ReadOnly=true,WordWrap=true,BackColor=Navy,ForeColor=Color.White,BorderStyle=BorderStyle.None,Font=new Font("Consolas",10)};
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
        WindowState=FormWindowState.Maximized; ClientSize=new Size(1100,740); MinimumSize=new Size(900,740); AutoScaleMode=AutoScaleMode.Dpi;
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
        LoadAuditHistory();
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
        foreach(var pair in new[]{("id","Session ID"),("endpoint","IP : Port"),("connected","Kết nối lúc"),("action","Action gần nhất"),("account","User ID"),("role","Vai trò")}){int i=clients.Columns.Add(pair.Item1,pair.Item2);clients.Columns[i].SortMode=DataGridViewColumnSortMode.NotSortable;}
        clients.Columns[0].FillWeight=150;clients.Columns[2].FillWeight=70;body.Controls.Add(clients,0,1);body.Controls.Add(LabelOf("Danh sách dựa trên sự kiện Connected / Disconnected hiện có của TCP Server.",9,Muted),0,2);p.Controls.Add(body);return p;
    }
    TabPage BuildLogTab()
    {
        var p=Page("03  LOG & ERROR");
        var body=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=3,ColumnCount=1};
        body.RowStyles.Add(new RowStyle(SizeType.Absolute,42));body.RowStyles.Add(new RowStyle(SizeType.Absolute,84));body.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        body.Controls.Add(LabelOf("Trung tâm giám sát  /  Audit center",16,Ink,true),0,0);
        var tools=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=true,AutoScroll=true};
        filter.Items.AddRange(new object[]{"ALL","INFO","CLIENT","RECV","SEND","DATABASE","WARNING","ERROR"});filter.SelectedIndex=0;
        tools.Controls.Add(filter);tools.Controls.Add(search);var clear=new Button();ButtonStyle(clear,"Xóa hiển thị",Muted);clear.Height=30;
        clear.Click+=(_,_)=>{entries.Clear();RefreshLog();};tools.Controls.Add(clear);
        var export=new Button();ButtonStyle(export,"Xuất nhật ký",Teal);export.Height=30;export.Width=130;export.Click+=(_,_)=>ExportAudit();tools.Controls.Add(export);
        var reload=new Button();ButtonStyle(reload,"Tải lịch sử",Muted);reload.Height=30;reload.Width=120;reload.Click+=(_,_)=>LoadAuditHistory();tools.Controls.Add(reload);
        tools.Controls.Add(storageStatus);body.Controls.Add(tools,0,1);
        var activity=Page("LỊCH SỬ THAO TÁC");var sql=Page("NHẬT KÝ SQL");var error=Page("CẢNH BÁO / LỖI");
        logTabs.DrawItem+=(_,e)=>{bool active=e.Index==logTabs.SelectedIndex;using var brush=new SolidBrush(active?Teal:Color.White);e.Graphics.FillRectangle(brush,e.Bounds);TextRenderer.DrawText(e.Graphics,logTabs.TabPages[e.Index].Text,Font,e.Bounds,active?Color.White:Ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);};
        var layout=new SplitContainer{Dock=DockStyle.Fill,Orientation=Orientation.Horizontal,SplitterWidth=6,BackColor=Bg};
        var upper=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2};upper.RowStyles.Add(new RowStyle(SizeType.Percent,78));upper.RowStyles.Add(new RowStyle(SizeType.Percent,22));
        bool sized=false;layout.SizeChanged+=(_,_)=>{if(!sized&&layout.Height>=220){layout.SplitterDistance=(int)(layout.Height*0.36);sized=true;}};
        history.BackgroundColor=Color.White;history.BorderStyle=BorderStyle.None;history.EnableHeadersVisualStyles=false;history.ColumnHeadersDefaultCellStyle.BackColor=Navy;history.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;history.ColumnHeadersDefaultCellStyle.SelectionBackColor=Navy;history.ColumnHeadersHeight=32;history.RowTemplate.Height=28;history.DefaultCellStyle.SelectionBackColor=Teal;history.DefaultCellStyle.SelectionForeColor=Color.White;
        foreach(var h in new[]{"Giờ","Action","Request ID","Kết quả","Độ trễ"}){int c=history.Columns.Add("c"+history.Columns.Count,h);history.Columns[c].SortMode=DataGridViewColumnSortMode.NotSortable;}
        history.Columns[2].FillWeight=180;history.Columns[0].FillWeight=65;history.Columns[4].FillWeight=65;
        upper.Controls.Add(history,0,0);upper.Controls.Add(log,0,1);layout.Panel1.Controls.Add(upper);
        var details=new SplitContainer{Dock=DockStyle.Fill,Orientation=Orientation.Vertical,SplitterWidth=6,BackColor=Bg};
        var right=new SplitContainer{Dock=DockStyle.Fill,Orientation=Orientation.Vertical,SplitterWidth=6,BackColor=Bg};details.Panel2.Controls.Add(right);
        bool widthSized=false,rightSized=false;details.SizeChanged+=(_,_)=>{if(!widthSized&&details.Width>=300){details.SplitterDistance=details.Width/3;widthSized=true;}};right.SizeChanged+=(_,_)=>{if(!rightSized&&right.Width>=200){right.SplitterDistance=right.Width/2;rightSized=true;}};
        void Pane(string title,RichTextBox box,int col,Color color){var panel=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=2,ColumnCount=1,BackColor=Color.White,Margin=new Padding(2)};panel.RowStyles.Add(new RowStyle(SizeType.Absolute,28));panel.RowStyles.Add(new RowStyle(SizeType.Percent,100));var bar=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=new Padding(0)};bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,78));bar.Controls.Add(LabelOf(title,9,color,true),0,0);var copy=new Button{Text="Sao chép",Dock=DockStyle.Fill,FlatStyle=FlatStyle.Flat,ForeColor=color,BackColor=Color.White,Margin=new Padding(0),Cursor=Cursors.Hand,Font=new Font("Segoe UI",9)};copy.FlatAppearance.BorderSize=0;copy.Click+=(_,_)=>{if(box.TextLength>0)try{Clipboard.SetText(box.Text);}catch(System.Runtime.InteropServices.ExternalException){MessageBox.Show("Clipboard đang bận, vui lòng thử lại.");}};bar.Controls.Add(copy,1,0);panel.Controls.Add(bar,0,0);panel.Controls.Add(box,0,1);(col==0?details.Panel1:col==1?right.Panel1:right.Panel2).Controls.Add(panel);}
        Pane("01  JSON REQUEST",requestDetail,0,Teal);Pane("02  SQL / MYSQL",sqlDetail,1,Ink);Pane("03  JSON RESPONSE",responseDetail,2,Teal);
        layout.Panel2.Controls.Add(details);activity.Controls.Add(layout);sql.Controls.Add(sqlLog);error.Controls.Add(errorLog);
        logTabs.TabPages.AddRange(new[]{activity,sql,error});body.Controls.Add(logTabs,0,2);
        history.SelectionChanged+=(_,_)=>{if(!rebuilding)ShowDetails();};
        logTabs.SelectedIndexChanged+=(_,_)=>{filter.SelectedIndex=0;RefreshLog();};filter.SelectedIndexChanged+=(_,_)=>RefreshLog();search.TextChanged+=(_,_)=>RefreshLog();p.Controls.Add(body);return p;
    }
    static string[] HeaderParts(string message)=>message.Split(" JSON ",2,StringSplitOptions.None)[0].Split(' ',StringSplitOptions.RemoveEmptyEntries);
    static string JsonPart(string message){int i=message.IndexOf(" JSON ",StringComparison.Ordinal);if(i<0)return "Không có JSON.";var raw=message[(i+6)..];try{using var doc=System.Text.Json.JsonDocument.Parse(raw);return System.Text.Json.JsonSerializer.Serialize(doc.RootElement,new System.Text.Json.JsonSerializerOptions{WriteIndented=true});}catch(System.Text.Json.JsonException){return raw;}}
    void ShowDetails(){
        requestDetail.Clear();sqlDetail.Clear();responseDetail.Clear();
        if(history.CurrentRow?.Tag is not string id)return;
        var reqs=entries.Where(e=>e.Kind=="RECV"&&HeaderParts(e.Message).ElementAtOrDefault(3)==id).ToList();
        if(reqs.Count!=1){requestDetail.Text="Request ID không duy nhất hoặc đã hết lịch sử; không ghép dữ liệu để tránh nhầm.";return;}
        requestDetail.Text=JsonPart(reqs[0].Message);
        sqlDetail.Text=string.Join(Environment.NewLine,entries.Where(e=>(e.Kind=="DATABASE"&&HeaderParts(e.Message).ElementAtOrDefault(1)==id)||(e.Kind=="ERROR"&&e.Message.StartsWith("ERROR DATABASE "+id+" ",StringComparison.Ordinal))).Select(e=>e.Message));
        if(sqlDetail.TextLength==0)sqlDetail.Text="Chưa có sự kiện SQL cho yêu cầu này.";
        var replies=entries.Where(e=>e.Kind=="SEND"&&HeaderParts(e.Message).ElementAtOrDefault(1)==id).ToList();
        responseDetail.Text=replies.Count==1?JsonPart(replies[0].Message):replies.Count==0?"Chưa có phản hồi.":"Nhiều phản hồi cùng ID; không ghép dữ liệu.";
    }
    void Ui(Action a){if(IsDisposed||Disposing||!IsHandleCreated)return;try{if(InvokeRequired)BeginInvoke((Action)(()=>{if(!IsDisposed&&!Disposing)a();}));else a();}catch(InvalidOperationException){}}
    void Log(string s)=>Ui(()=>Record(s));
    void Record(string s)
    {
        // Network and database diagnostics are redacted before reaching the UI.
        string kind=s.StartsWith("RECV ")?"RECV":s.StartsWith("SEND ")?"SEND":s.StartsWith("MySQL")||s.StartsWith("DATABASE ")?"DATABASE":s.StartsWith("WARNING ")?"WARNING":s.StartsWith("ERROR ")?"ERROR":s.Contains("error",StringComparison.OrdinalIgnoreCase)||s.StartsWith("Start failed")||s.StartsWith("Client ended")||s.StartsWith("Invalid request")?"ERROR":s.StartsWith("Connected ")||s.StartsWith("Disconnected ")||s.StartsWith("SESSION ")?"CLIENT":"INFO";
        if(kind=="RECV")received.Text=(++requestCount).ToString();if(kind=="SEND")sent.Text=(++responseCount).ToString();if(kind=="ERROR"||kind=="WARNING")errors.Text=(++errorCount).ToString();
        var parts=s.Split(' ',StringSplitOptions.RemoveEmptyEntries);
        if(parts.Length>=2&&Guid.TryParse(parts[1],out var id)){
            string key=id.ToString();
            if(parts[0]=="Connected"&&!sessions.ContainsKey(key)){int row=clients.Rows.Add(key,parts.Length>=3?parts[2]:"—",DateTime.Now.ToString("HH:mm:ss"),"—","—","guest");sessions[key]=clients.Rows[row];}
            else if(parts[0]=="Disconnected"&&sessions.Remove(key,out var row))clients.Rows.Remove(row);
            else if(parts[0]=="SESSION"&&parts.Length>=4&&sessions.TryGetValue(key,out var authenticated)){authenticated.Cells[4].Value=parts[2];authenticated.Cells[5].Value=parts[3];}
            else if(parts[0]=="RECV"&&parts.Length>=3&&sessions.TryGetValue(key,out var active))active.Cells[3].Value=parts[2];
        }
        // Persist the already-redacted entry before updating the bounded display.
        if(s.Length>6000)s=s[..6000]+" … [preview truncated]";
        var entry=(DateTime.Now,kind,s.Replace('\r',' ').Replace('\n',' '));entries.Add(entry);
        try{AuditStore.Append(new AuditEntry(entry.Item1,entry.Item2,entry.Item3));storageStatus.Text="Lưu nhật ký: OK";storageStatus.ForeColor=Teal;}catch(Exception){storageStatus.Text="Lỗi lưu nhật ký – kiểm tra ổ đĩa / quyền ghi";storageStatus.ForeColor=Red;}
        if(entries.Count>3000){entries.RemoveRange(0,500);RefreshLog();}else {AppendToViews(entry);UpdateHistory(entry);if(logTabs.SelectedIndex==0)ShowDetails();}
    }
    void LoadAuditHistory()
    {
        try{
            var rows=AuditStore.Read(DateTime.MinValue,DateTime.MaxValue,3000);
            entries.Clear();entries.AddRange(rows.Select(e=>(e.Time,e.Kind,e.Message)));RefreshLog();
            storageStatus.Text=$"Lịch sử: {rows.Count} sự kiện gần nhất";storageStatus.ForeColor=Teal;
        }catch(Exception){storageStatus.Text="Không đọc được lịch sử";storageStatus.ForeColor=Red;}
    }
    void ExportAudit()
    {
        using var dialog=new Form{Text="Xuất nhật ký RentMTB",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(470,290),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,Font=Font};
        var panel=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(16),ColumnCount=2,RowCount=6};
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,130));panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        for(int i=0;i<6;i++)panel.RowStyles.Add(new RowStyle(SizeType.Percent,100f/6));
        var from=new DateTimePicker{Format=DateTimePickerFormat.Short,Value=DateTime.Today.AddDays(-7),Dock=DockStyle.Fill};
        var to=new DateTimePicker{Format=DateTimePickerFormat.Short,Value=DateTime.Today,Dock=DockStyle.Fill};
        var kind=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill};kind.Items.AddRange(new object[]{"ALL","ACTIVITY","DATABASE","ERROR","INFO","CLIENT","RECV","SEND","WARNING"});kind.SelectedIndex=0;
        var keyword=new TextBox{Text=search.Text,Dock=DockStyle.Fill};
        var source=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill};source.Items.AddRange(new object[]{"Lịch sử đã lưu","Bộ nhớ hiện tại"});source.SelectedIndex=0;
        void Field(string title,Control control,int row){panel.Controls.Add(LabelOf(title,10,Ink),0,row);panel.Controls.Add(control,1,row);}
        Field("Từ ngày",from,0);Field("Đến ngày",to,1);Field("Loại nhật ký",kind,2);Field("Từ khóa",keyword,3);Field("Nguồn",source,4);
        var ok=new Button{Text="Chọn file xuất",DialogResult=DialogResult.OK,Dock=DockStyle.Fill};panel.Controls.Add(ok,1,5);dialog.AcceptButton=ok;dialog.Controls.Add(panel);
        if(dialog.ShowDialog(this)!=DialogResult.OK)return;
        if(from.Value.Date>to.Value.Date){MessageBox.Show("Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.");return;}
        try{
            var begin=from.Value.Date;var end=to.Value.Date.AddDays(1).AddTicks(-1);
            var rows=source.SelectedIndex==0?AuditStore.Read(begin,end):entries.Select(e=>new AuditEntry(e.Time,e.Kind,e.Message)).ToList();
            string selected=kind.SelectedItem?.ToString()??"ALL";
            rows=rows.Where(e=>e.Time>=begin&&e.Time<=end&&(selected=="ALL"||selected==e.Kind||(selected=="ACTIVITY"&&(e.Kind is "INFO" or "CLIENT" or "RECV" or "SEND"))||(selected=="DATABASE"&&e.Message.StartsWith("ERROR DATABASE ",StringComparison.Ordinal))||(selected=="ERROR"&&e.Kind=="WARNING"))&&(string.IsNullOrWhiteSpace(keyword.Text)||e.Message.Contains(keyword.Text,StringComparison.OrdinalIgnoreCase)||e.Kind.Contains(keyword.Text,StringComparison.OrdinalIgnoreCase))).ToList();
            if(rows.Count==0){MessageBox.Show("Không có nhật ký phù hợp bộ lọc.");return;}
            using var save=new SaveFileDialog{Filter="Text (*.txt)|*.txt|Log (*.log)|*.log|JSON (*.json)|*.json",FileName="RentMTB-audit-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"),DefaultExt="txt",AddExtension=true,OverwritePrompt=true};
            if(save.ShowDialog(this)!=DialogResult.OK)return;
            AuditStore.Export(save.FileName,rows);MessageBox.Show($"Đã xuất {rows.Count} sự kiện.\n{save.FileName}","Xuất nhật ký",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }catch(Exception ex){MessageBox.Show("Không thể xuất nhật ký: "+ex.GetType().Name,"Xuất nhật ký",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }
    bool Matches((DateTime Time,string Kind,string Message) e)=>(filter.SelectedIndex<=0||Equals(filter.SelectedItem,e.Kind))&&(string.IsNullOrWhiteSpace(search.Text)||e.Message.Contains(search.Text,StringComparison.OrdinalIgnoreCase)||e.Kind.Contains(search.Text,StringComparison.OrdinalIgnoreCase));
    void AppendToViews((DateTime Time,string Kind,string Message) e){
        if(!Matches(e))return;
        if(e.Kind=="DATABASE"||e.Message.StartsWith("ERROR DATABASE ",StringComparison.Ordinal))Append(sqlLog,e);
        if(e.Kind is "ERROR" or "WARNING")Append(errorLog,e);
        if(e.Kind is "INFO" or "CLIENT" or "RECV" or "SEND")Append(log,e);
    }
    void Append(RichTextBox target,(DateTime Time,string Kind,string Message) e){target.SelectionStart=target.TextLength;target.SelectionColor=e.Kind switch{"ERROR"=>Color.FromArgb(255,160,160),"WARNING"=>Color.FromArgb(253,186,116),"RECV"=>Color.FromArgb(147,197,253),"SEND"=>Color.FromArgb(134,239,172),"DATABASE"=>Color.FromArgb(253,230,138),_=>Color.FromArgb(219,229,239)};var message=e.Message.StartsWith(e.Kind+" ",StringComparison.OrdinalIgnoreCase)?e.Message.Substring(e.Kind.Length+1):e.Message;target.AppendText($"[{e.Time:HH:mm:ss}]  {e.Kind,-9}  {message}{Environment.NewLine}");target.ScrollToCaret();}
    void UpdateHistory((DateTime Time,string Kind,string Message) e){
        var parts=HeaderParts(e.Message);
        if(e.Kind=="RECV"&&parts.Length>=4&&Matches(e)){int n=history.Rows.Add(e.Time.ToString("HH:mm:ss"),parts[2],parts[3],"Đang xử lý","—");history.Rows[n].Tag=parts[3];}
        if(e.Kind=="SEND"&&parts.Length>=5){var rows=history.Rows.Cast<DataGridViewRow>().Where(r=>Equals(r.Tag,parts[1])).ToList();if(rows.Count==1){rows[0].Cells[3].Value=parts[2]=="True"?"Thành công":"Từ chối";rows[0].Cells[4].Value=parts[3]+" ms";}else foreach(var row in rows)row.Cells[3].Value="Trùng ID";}
    }
    void RefreshLog(){
        rebuilding=true;try{log.Clear();sqlLog.Clear();errorLog.Clear();history.Rows.Clear();foreach(var e in entries){AppendToViews(e);UpdateHistory(e);}}finally{rebuilding=false;}ShowDetails();
    }
    void SetState(bool running,bool working){busy=working;start.Enabled=!running&&!working;stop.Enabled=running&&!working;start.BackColor=start.Enabled?Teal:Color.FromArgb(226,232,240);stop.BackColor=stop.Enabled?Red:Color.FromArgb(226,232,240);foreach(var c in new Control[]{ip,port,host,dbPort,user,password})c.Enabled=!running&&!working;status.Text=working?"PROCESSING…":running?"ONLINE":"OFFLINE";status.ForeColor=running?Color.FromArgb(134,239,172):Color.FromArgb(255,190,190);}
    async Task StartAsync()
    {
        if(busy||server!=null)return;
        if(!IPAddress.TryParse(ip.Text.Trim(),out var address)){MessageBox.Show("Listen IP không hợp lệ.");return;}
        SetState(false,true);dbStatus.Text="MySQL: đang kiểm tra...";dbStatus.ForeColor=Muted;
        int run=++generation;
        try{
            var cs=new MySqlConnectionStringBuilder{Server=host.Text.Trim(),Port=(uint)dbPort.Value,UserID=user.Text.Trim(),Password=password.Text,Database="rentmtb",ConnectionTimeout=5};
            var db=new DbHelper(cs.ConnectionString);using var dbAudit=RentMTB.Server.Monitoring.DbAudit.Begin(Log,"startup");int n=await db.TestAsync();Log($"MySQL OK; categories={n}");dbStatus.Text="MySQL: kết nối thành công";dbStatus.ForeColor=Teal;
            server=new TcpServer(new RequestDispatcher(db),s=>Ui(()=>{if(run==generation)Record(s);}),count=>Ui(()=>{if(run==generation)online.Text=count.ToString();}));
            server.Start(address,(int)port.Value);started=DateTime.Now;SetState(true,false);
        }catch(Exception ex){if(server!=null){try{await server.DisposeAsync();}catch(Exception cleanup){Log("Cleanup error: "+cleanup.GetType().Name);}}server=null;started=null;generation++;sessions.Clear();clients.Rows.Clear();online.Text="0";dbStatus.Text="MySQL / TCP: kiểm tra cấu hình";dbStatus.ForeColor=Red;Log("Start failed: "+ex.GetType().Name);SetState(false,false);MessageBox.Show("Kiểm tra MySQL, mật khẩu, IP và TCP port.","Không thể khởi động",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }
    async Task StopAsync(){if(busy||server==null)return;SetState(true,true);try{await server.DisposeAsync();}catch(Exception ex){Log("Stop error: "+ex.GetType().Name);}finally{server=null;generation++;started=null;sessions.Clear();clients.Rows.Clear();online.Text="0";dbStatus.Text="MySQL: Server đã dừng";dbStatus.ForeColor=Muted;SetState(false,false);}}
    async void OnClosing(object? sender,FormClosingEventArgs e){if(closing)return;if(busy){e.Cancel=true;return;}if(server!=null){e.Cancel=true;await StopAsync();closing=true;Close();}}
}
