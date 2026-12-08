using System.Text.Json;
namespace RentMTB.Client.GUI.Common;
internal static class DetailView {
 internal static void Show(Form parent,string title,JsonElement row){
  using var f=new Form{Text=title,Width=820,Height=680,MinimumSize=new Size(560,400)};
  var shell=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(16)};shell.RowStyles.Add(new RowStyle(SizeType.Absolute,76));shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));shell.RowStyles.Add(new RowStyle(SizeType.Absolute,48));f.Controls.Add(shell);
  var header=new Label{Text=title+"\nRentMTB  •  Chi tiết bản ghi",Dock=DockStyle.Fill,BackColor=UiTheme.Navy,Font=new Font("Segoe UI",16,FontStyle.Bold),Padding=new Padding(12),UseMnemonic=false};shell.Controls.Add(header,0,0);
  var grid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};grid.Columns.Add("field","Thông tin");grid.Columns.Add("value","Nội dung");grid.Columns[0].FillWeight=35;grid.Columns[1].FillWeight=65;grid.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
  foreach(var property in row.EnumerateObject())grid.Rows.Add(GridLabels.Header(property.Name),GridLabels.Value(property.Name,property.Value.ToString()));shell.Controls.Add(grid,0,1);var close=new Button{Text="Đóng",Dock=DockStyle.Right,Width=120};shell.Controls.Add(close,0,2);close.Click+=(_,_)=>f.Close();UiTheme.Apply(f);header.ForeColor=Color.White;f.ShowDialog(parent);
 }
}
