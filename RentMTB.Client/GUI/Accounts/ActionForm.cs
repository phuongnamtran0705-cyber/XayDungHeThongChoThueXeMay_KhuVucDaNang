using System.Text.Json;
using RentMTB.Client.Network;
using RentMTB.Client.GUI.Common;
namespace RentMTB.Client.GUI.Accounts;
public record Field(string Key,string Label,string Kind="text",string[]? Options=null,string Default="");
public sealed class ActionForm : Form {
 public ActionForm(TcpClientService network,string title,string action,Field[] fields){Text=title;Width=650;Height=Math.Min(760,180+fields.Length*77);StartPosition=FormStartPosition.CenterParent;
  var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(25)};var inputs=new Dictionary<Field,Control>();
  foreach(var field in fields){panel.Controls.Add(new Label{Text=field.Label,AutoSize=true});Control input;
   if(field.Options!=null){var combo=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=550};combo.Items.AddRange(field.Options);combo.SelectedIndex=0;input=combo;}
   else input=new TextBox{Width=550,UseSystemPasswordChar=field.Kind=="password",Text=field.Default};inputs[field]=input;panel.Controls.Add(input);}
  var send=new Button{Text="Lưu / Gửi yêu cầu",AutoSize=true};panel.Controls.Add(send);Controls.Add(panel); UiTheme.Apply(this);
  send.Click+=async(_,_)=>{send.Enabled=false;try{var data=new Dictionary<string,object>();foreach(var (f,c) in inputs){if(f.Kind=="id"){if(!ulong.TryParse(c.Text,out var id)||id==0)throw new ArgumentException("ID phải là số dương");data[f.Key]=id;}else data[f.Key]=c.Text;}var r=await network.SendAsync(action,data);MessageBox.Show(r.Message);if(r.Success){DialogResult=DialogResult.OK;Close();}}catch(Exception ex){MessageBox.Show(ex.Message);}finally{if(!IsDisposed)send.Enabled=true;}};
 }
}
public sealed class ListForm : Form {
 public ListForm(TcpClientService network,string title,string action){Text=title;Width=950;Height=520;StartPosition=FormStartPosition.CenterParent;var grid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.DisplayedCells};var refresh=new Button{Text="Tải lại",Dock=DockStyle.Top};Controls.Add(grid);Controls.Add(refresh); UiTheme.Apply(this);
  async Task LoadRows(){refresh.Enabled=false;try{var r=await network.SendAsync(action);if(!r.Success){MessageBox.Show(r.Message);return;}grid.Rows.Clear();grid.Columns.Clear();var rows=r.Data.EnumerateArray().ToArray();if(rows.Length==0)return;var keys=rows[0].EnumerateObject().Select(p=>p.Name).ToArray();foreach(var key in keys)grid.Columns.Add(key,key);foreach(var row in rows)grid.Rows.Add(keys.Select(k=>(object)row.GetProperty(k).ToString()).ToArray());}catch(Exception ex){MessageBox.Show(ex.Message);}finally{if(!IsDisposed)refresh.Enabled=true;}}
  Shown+=async(_,_)=>await LoadRows();refresh.Click+=async(_,_)=>await LoadRows();
 }
}
