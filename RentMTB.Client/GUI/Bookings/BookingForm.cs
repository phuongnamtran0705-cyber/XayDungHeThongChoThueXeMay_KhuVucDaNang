using RentMTB.Client.Network;
using System.Globalization;
using RentMTB.Client.GUI.Common;
namespace RentMTB.Client.GUI.Bookings;

public sealed class BookingForm : Form
{
    public BookingForm(TcpClientService network)
    {
        Text="Đặt thuê xe"; Width=650; Height=760; StartPosition=FormStartPosition.CenterParent;
        var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(25)};
        var vehicle=new TextBox{Width=550,PlaceholderText="ID xe từ danh sách tìm xe"};
        var start=new DateTimePicker{Width=550,Format=DateTimePickerFormat.Custom,CustomFormat="yyyy-MM-dd HH:mm",Value=DateTime.Now.AddHours(1)};
        var end=new DateTimePicker{Width=550,Format=DateTimePickerFormat.Custom,CustomFormat="yyyy-MM-dd HH:mm",Value=DateTime.Now.AddDays(1).AddHours(1)};
        var receive=new ComboBox{Width=550,DropDownStyle=ComboBoxStyle.DropDownList}; receive.Items.AddRange(["pickup","delivery"]);receive.SelectedIndex=0;
        var method=new ComboBox{Width=550,DropDownStyle=ComboBoxStyle.DropDownList}; method.Items.AddRange(["cash","bank_transfer","vietqr"]);method.SelectedIndex=0;
        var address=new TextBox{Width=550}; var note=new TextBox{Width=550};
        var quote=new Button{Text="Kiểm tra lịch và báo giá",Width=550,Height=35};
        var create=new Button{Text="Xác nhận đặt xe",Width=550,Height=35};
        var result=new Label{AutoSize=true,MaximumSize=new Size(550,0)};
        void Add(string label,Control control){panel.Controls.Add(new Label{Text=label,AutoSize=true});panel.Controls.Add(control);}
        Add("ID xe",vehicle);Add("Bắt đầu thuê (giờ Việt Nam)",start);Add("Kết thúc thuê",end);Add("Nhận xe: pickup tại cửa hàng / delivery giao xe",receive);Add("Địa chỉ giao xe",address);Add("Phương thức thanh toán dự kiến",method);Add("Ghi chú",note);
        panel.Controls.AddRange([quote,create,result]);Controls.Add(panel); UiTheme.Apply(this);
        async Task Send(bool booking)
        {
            if(!ulong.TryParse(vehicle.Text,out var id)||id==0){MessageBox.Show("ID xe phải là số dương");return;}
            var data=new{vehicleId=id,startAt=start.Value.ToString("yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture),endAt=end.Value.ToString("yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture),receiveMethod=receive.Text,deliveryAddress=address.Text,paymentMethod=method.Text,note=note.Text};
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
