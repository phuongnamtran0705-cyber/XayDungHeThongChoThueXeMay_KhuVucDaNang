using RentMTB.Client.Network;
using System.Globalization;
using RentMTB.Client.GUI.Common;
namespace RentMTB.Client.GUI.Bookings;

public sealed class BookingForm : Form
{
    public BookingForm(TcpClientService network, ulong? vehicleId=null, string vehicleName="")
    {
        Text="Đặt thuê xe"; Width=750; Height=820; MinimumSize=new Size(620,500); StartPosition=FormStartPosition.CenterParent;
        var header=new Label{Text="Đặt thuê xe  •  RentMTB",Dock=DockStyle.Top,Height=65,BackColor=UiTheme.Navy,ForeColor=Color.White,Font=new Font("Segoe UI",18,FontStyle.Bold),Padding=new Padding(18)};
        var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(25)};
        var vehicle=new TextBox{Width=550,PlaceholderText="ID xe từ danh sách tìm xe",Text=vehicleId?.ToString()??"",ReadOnly=vehicleId.HasValue};
        var start=new DateTimePicker{Width=550,Format=DateTimePickerFormat.Custom,CustomFormat="yyyy-MM-dd HH:mm",Value=DateTime.Now.AddHours(1)};
        var end=new DateTimePicker{Width=550,Format=DateTimePickerFormat.Custom,CustomFormat="yyyy-MM-dd HH:mm",Value=DateTime.Now.AddDays(1).AddHours(1)};
        var receive=new ComboBox{Width=550,DropDownStyle=ComboBoxStyle.DropDownList}; receive.Items.AddRange(["Nhận tại cửa hàng","Giao tận nơi"]);receive.SelectedIndex=0;
        var method=new ComboBox{Width=550,DropDownStyle=ComboBoxStyle.DropDownList}; method.Items.AddRange(["Tiền mặt","Chuyển khoản demo","VietQR demo"]);method.SelectedIndex=0;
        var address=new TextBox{Width=550}; var note=new TextBox{Width=550};address.Enabled=false;receive.SelectedIndexChanged+=(_,_)=>address.Enabled=receive.SelectedIndex==1;
        var quote=new Button{Text="Kiểm tra lịch và báo giá",Width=550,Height=35};
        var create=new Button{Text="Xác nhận đặt xe",Width=550,Height=35};
        var result=new Label{AutoSize=true,MaximumSize=new Size(550,0)};
        void Add(string label,Control control){panel.Controls.Add(new Label{Text=label,AutoSize=true});panel.Controls.Add(control);}
        if(vehicleId.HasValue)Add("Xe đã chọn",new Label{Text=vehicleName.Length>0?vehicleName:"Xe #"+vehicleId,AutoSize=true});else Add("ID xe",vehicle);Add("Bắt đầu thuê (giờ Việt Nam)",start);Add("Kết thúc thuê",end);Add("Hình thức nhận xe",receive);Add("Địa chỉ giao xe",address);Add("Phương thức thanh toán dự kiến",method);Add("Ghi chú",note);
        panel.Controls.AddRange([quote,create,result]);Controls.Add(panel);Controls.Add(header); UiTheme.Apply(this);header.ForeColor=Color.White;UiTheme.ButtonStyle(create,true);
        async Task Send(bool booking)
        {
            if(!ulong.TryParse(vehicle.Text,out var id)||id==0){MessageBox.Show("ID xe phải là số dương");return;}
            if(end.Value<=start.Value){MessageBox.Show("Thời điểm trả xe phải sau thời điểm nhận xe");return;}if(receive.SelectedIndex==1&&string.IsNullOrWhiteSpace(address.Text)){MessageBox.Show("Nhập địa chỉ giao xe");return;}
            var data=new{vehicleId=id,startAt=start.Value.ToString("yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture),endAt=end.Value.ToString("yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture),receiveMethod=receive.SelectedIndex==1?"delivery":"pickup",deliveryAddress=address.Text,paymentMethod=new[]{"cash","bank_transfer","vietqr"}[method.SelectedIndex],note=note.Text};
            quote.Enabled=create.Enabled=false;
            try
            {
                var r=await network.SendAsync(booking?"CREATE_BOOKING":"QUOTE_BOOKING",data);
                if(!r.Success){result.Text=r.Message;MessageBox.Show(r.Message);return;}
                var q=booking?r.Data.GetProperty("quote"):r.Data;
                string V(string k)=>q.GetProperty(k).ToString();
                result.Text=$"Số ngày: {V("rentalDays")} | Tiền thuê: {V("rentalPrice")}\nPhí giao: {V("deliveryFee")} | Cọc: {V("depositAmount")}\nTổng: {V("totalAmount")} VND";
                if(booking){MessageBox.Show(r.Message+"\n"+result.Text);DialogResult=DialogResult.OK;Close();}
            }
            catch(Exception ex){MessageBox.Show(ex.Message);}
            finally{if(!IsDisposed)quote.Enabled=create.Enabled=true;}
        }
        quote.Click+=async(_,_)=>await Send(false);
        create.Click+=async(_,_)=>{if(MessageBox.Show("Server sẽ tính lại giá và kiểm tra lịch. Bạn muốn đặt xe?","Xác nhận",MessageBoxButtons.YesNo)==DialogResult.Yes)await Send(true);};
    }
}
