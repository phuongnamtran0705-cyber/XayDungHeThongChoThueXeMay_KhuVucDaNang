# RentMTB V3.0 – Hệ thống cho thuê xe máy khu vực Đà Nẵng

Đồ án môn **Lập trình mạng**. Ứng dụng desktop quản lý và kết nối khách hàng với các cơ sở cho thuê xe máy. Admin quản lý nền tảng và trực tiếp duyệt đơn thuê trên toàn hệ thống; một tài khoản chủ cửa hàng quản lý chung 7 cơ sở demo.

## 1. Công nghệ và kiến trúc

- C# WinForms, .NET 8, Windows x64.
- TCP Socket (`TcpListener` / `TcpClient`), bản tin JSON UTF-8 có tiền tố độ dài, requestId để đối chiếu yêu cầu và phản hồi.
- MySQL Server, MySqlConnector tại Server; Client không truy cập trực tiếp database.
- Không sử dụng website hoặc HTTP API cho giao tiếp Client–Server.

```text
Client WinForms (nhiều phiên)
        | TCP / JSON (5000)
        v
Server WinForms + xử lý nghiệp vụ + kiểm tra phân quyền
        | MySqlConnector (3306 mặc định)
        v
MySQL: rentmtb
```

| Thành phần | Nhiệm vụ |
|---|---|
| RentMTB.Client | Giao diện, kết nối, gửi yêu cầu và hiển thị kết quả |
| RentMTB.Server | Tiếp nhận kết nối, xác thực, phân quyền, nghiệp vụ, SQL, giám sát |
| RentMTB.Shared | Giao thức và thành phần dùng chung |
| database | Schema và các script tạo dữ liệu demo |
| docs | Tài liệu kỹ thuật, phân công và báo cáo |
| RentMTB_V3_Task1_Thinh/Test-Tcp.ps1 | Kiểm thử TCP tự động |

## 2. Chức năng

| Vai trò | Chức năng chính |
|---|---|
| Admin | Quản lý tài khoản, phê duyệt cửa hàng, xem và duyệt/từ chối đơn thuê toàn hệ thống |
| Chủ cửa hàng | Quản lý các cơ sở, phương tiện và nhân viên thuộc quyền sở hữu |
| Lễ tân | Xử lý đơn thuộc cơ sở, thanh toán demo, hợp đồng demo, phân công giao nhận |
| Kỹ thuật viên | Giao nhận xe, biên bản, trả xe, cứu hộ theo phạm vi được phân công |
| Khách hàng | Tìm kiếm/lọc phương tiện, đặt thuê, theo dõi đơn, đánh giá |

Dữ liệu demo gồm 60 xe, 4 loại xe và 7 cơ sở đã được Admin phê duyệt: Hải Châu (30 xe), Thanh Khê, Sơn Trà, Ngũ Hành Sơn, Liên Chiểu, Cẩm Lệ, Hòa Vang (mỗi nơi 5 xe). Các tên khu vực dùng làm nhãn tìm kiếm; cửa hàng, biển số và dữ liệu xe chỉ mang tính minh họa.

Server có ba tab giám sát chính, theo dõi kết nối Client, Request/Response JSON, SQL, lỗi và hoạt động. Advanced Audit Center hỗ trợ lọc và xuất TXT, LOG, JSON; nhật ký lưu theo ngày tại `%LOCALAPPDATA%\RentMTB\Audit` trên máy Server. Dữ liệu nhạy cảm trong payload được che theo cơ chế hiện có.

## 3. Yêu cầu môi trường

- Windows 64-bit; .NET 8 SDK nếu chạy từ mã nguồn.
- MySQL Server 8.0 (8.0.16 trở lên theo cấu hình dự án ban đầu); MySQL Workbench để chạy SQL.
- Visual Studio có workload .NET desktop development hoặc VS Code + .NET SDK (chỉ cần cho phát triển).
- Bản publish self-contained win-x64 không cần cài thêm .NET SDK hoặc Visual Studio; máy Server vẫn cần kết nối MySQL.

## 4. Khởi tạo database mới

Chỉ áp dụng cho database demo mới. Nếu máy đã có `rentmtb` với 60 xe và 7 cơ sở thì không chạy lại toàn bộ seed. Sao lưu trước khi thay đổi dữ liệu hiện có. Không dùng các script demo trên dữ liệu thật.

Trong MySQL Workbench, mở và thực thi từng file SQL theo thứ tự sau, kiểm tra lỗi trước khi chuyển sang file tiếp theo:

1. `database/schema.sql`
2. `database/seed.sql`
3. `database/seed_accounts_demo.sql`
4. `database/seed_vehicles_demo.sql`
5. `database/seed_vehicles_extended_demo.sql`
6. `database/seed_danang_demo.sql`
7. `database/seed_single_owner.sql`

Dùng cùng phiên kết nối Workbench khi thực thi. Nếu bước 7 bị MySQL Error 1175, chạy `SET SQL_SAFE_UPDATES = 0;`, chạy lại riêng bước 7, rồi bật lại `SET SQL_SAFE_UPDATES = 1;`. Không chạy lại các seed trước bước 7 sau khi đã chuyển quyền sở hữu. Đây là thứ tự cài mới dự kiến theo các script hiện có; cần nghiệm thu trên database sạch trước khi phát hành rộng rãi.

Kiểm tra dữ liệu:

```sql
USE rentmtb;
SELECT (SELECT COUNT(*) FROM vehicles) AS TongSoXe,
       (SELECT COUNT(*) FROM shops) AS TongCuaHang,
       (SELECT COUNT(*) FROM users WHERE role='shop_owner' AND status='active') AS ChuHoatDong;
SELECT s.name, s.district, s.status, u.email AS owner_email
FROM shops s JOIN users u ON u.id=s.user_id;
```

Kết quả demo mới dự kiến: 60 xe, 7 cửa hàng, 1 chủ hoạt động; cả 7 cửa hàng thuộc `shop_owner@rentmtb.test`.

## 5. Chạy từ mã nguồn

```cmd
git clone https://github.com/phuongnamtran0705-cyber/XayDungHeThongChoThueXeMay_KhuVucDaNang.git
cd XayDungHeThongChoThueXeMay_KhuVucDaNang
dotnet restore
dotnet build RentMTB.sln
dotnet run --no-build --project RentMTB.Server
```

Trong giao diện Server nhập Listen IP `127.0.0.1`, TCP Port `5000`, MySQL Host `127.0.0.1`, MySQL Port `3306` (hoặc cổng thực tế), tài khoản MySQL và mật khẩu của máy. Nhấn START SERVER, kiểm tra ONLINE. Không lưu mật khẩu MySQL thật vào Git.

Mở CMD khác tại thư mục dự án:

```cmd
dotnet run --no-build --project RentMTB.Client
```

Client nhập IP `127.0.0.1`, Port `5000` và kết nối. Có thể mở nhiều Client bằng cùng lệnh.

## 6. Chạy bản phát hành EXE

Giải nén ZIP vào một thư mục. Giữ nguyên toàn bộ DLL và runtime đi kèm, không tách riêng EXE.

1. Khởi động MySQL và chuẩn bị database theo mục 4 nếu chưa có.
2. Mở `Server/RentMTB.Server.exe`, nhập cấu hình rồi START SERVER.
3. Mở `Client/RentMTB.Client.exe`, nhập IP Server và port 5000.
4. Đăng nhập tài khoản demo.

Máy Client không cần MySQL. Nếu Server báo trùng cổng, đóng phiên Server cũ trước khi chạy bản mới.

## 7. Tài khoản demo

Mật khẩu chung: `RentDemo2026!`. Chỉ dùng trong môi trường demo cô lập, không dùng cho hệ thống thật.

| Vai trò | Email |
|---|---|
| Admin | admin@rentmtb.test |
| Khách hàng | customer@rentmtb.test |
| Chủ cửa hàng | shop_owner@rentmtb.test |
| Lễ tân Hải Châu | receptionist@rentmtb.test |
| Kỹ thuật viên Hải Châu | technician@rentmtb.test |
| Lễ tân Ngũ Hành Sơn | receptionist.nguhanhson@rentmtb.test |
| Kỹ thuật viên Ngũ Hành Sơn | technician.nguhanhson@rentmtb.test |

Nhân viên các cơ sở khác dùng dạng `receptionist.<khuvuc>@rentmtb.test` hoặc `technician.<khuvuc>@rentmtb.test`, hậu tố `thanhkhe`, `sontra`, `nguhanhson`, `lienchieu`, `camle`, `hoavang`. Lễ tân và kỹ thuật viên phải thuộc cơ sở của đơn thuê. Các chủ cửa hàng demo dư đã được khóa bằng script chuyển quyền sở hữu.

## 8. Kết nối LAN

Hai máy cùng mạng nội bộ tin cậy. Trên máy Server đặt Listen IP `0.0.0.0` hoặc IPv4 Wi-Fi thực tế, giữ MySQL Host `127.0.0.1` nếu MySQL cùng máy. Chạy `ipconfig` để tìm IPv4 Wi-Fi/Ethernet; `netstat -ano | findstr :5000` để kiểm tra cổng LISTENING.

Nếu cần, mở CMD quyền Administrator trên mạng Private:

```cmd
netsh advfirewall firewall add rule name="RentMTB TCP 5000" dir=in action=allow protocol=TCP localport=5000 profile=private remoteip=localsubnet
```

Máy Client nhập IPv4 thực tế của máy Server (ví dụ `192.168.1.150`) và port 5000. Không dùng `0.0.0.0` làm IP đích. IP ví dụ có thể thay đổi theo mạng. Không tắt Firewall, không chuyển tiếp cổng ra Internet. Khi không còn sử dụng LAN, dừng Server hoặc đưa Listen IP về loopback; xóa quy tắc vừa tạo nếu không cần nữa.

## 9. Kiểm thử và kết quả ghi nhận ngày 08/12/2026

Để chạy TCP smoke test, khởi động Server trên `127.0.0.1:5000`, mở CMD tại thư mục mã nguồn:

```cmd
powershell -NoProfile -ExecutionPolicy Bypass -File RentMTB_V3_Task1_Thinh\Test-Tcp.ps1
```

| Kiểm thử | Kết quả ghi nhận |
|---|---|
| Build Debug | PASS (9,3 giây trong lần kiểm thử nhiệm vụ 5) |
| 4 TCP Client / 4 JSON response | PASS |
| Invalid envelope bị từ chối, kết nối vẫn sử dụng được | PASS |
| JSON sai cú pháp chỉ đóng Client gây lỗi | PASS |
| Khách hàng đặt xe, Admin duyệt đơn | PASS theo xác nhận người kiểm thử |
| Tạo và xem hợp đồng demo | PASS |
| Kiểm thử nghiệp vụ tiếp theo | Người kiểm thử xác nhận đã test xong; chưa có biên bản riêng từng ca |
| Xuất TXT / LOG / JSON | PASS, mẫu 57 sự kiện |
| Lọc DATABASE | PASS theo phạm vi nhật ký SQL và lỗi liên quan |
| Khôi phục lịch sử | PASS, 59 sự kiện trong lần kiểm thử |
| Che thông tin đăng nhập | PASS trên mẫu file xuất đã kiểm tra |
| Kết nối qua IPv4 Wi-Fi | PASS theo xác nhận người kiểm thử |
| Build Release và publish Server/Client win-x64 | PASS |
| Chạy trực tiếp EXE | Cần ghi nhận kết quả nghiệm thu riêng |
| LAN giữa hai máy vật lý, cài sạch database, lọc ngày, toàn vẹn dữ liệu và phân quyền đầy đủ | Cần nghiệm thu riêng; chưa có đủ bằng chứng PASS |

## 10. Đóng gói lại từ mã nguồn

```cmd
dotnet build RentMTB.sln -c Release
dotnet publish RentMTB.Server/RentMTB.Server.csproj -c Release -r win-x64 --self-contained true -o D:\RentMTB_Release_V3\Server
dotnet publish RentMTB.Client/RentMTB.Client.csproj -c Release -r win-x64 --self-contained true -o D:\RentMTB_Release_V3\Client
```

Sao chép `database`, tài liệu cần thiết trong `docs` và README vào thư mục release. Kiểm tra không có mật khẩu thật, cấu hình bí mật, nhật ký cá nhân hoặc dữ liệu thuê xe thật trước khi chia sẻ. Nén toàn bộ thư mục release thành ZIP. Không commit bin/obj, thư mục publish hay ZIP lớn vào nhánh mã nguồn; nếu cần phát hành, dùng GitHub Releases.

## 11. Phạm vi và giới hạn

Đây là đồ án học tập, không phải hệ thống thương mại. Thanh toán, ký hợp đồng và hoàn cọc là mô phỏng; không tích hợp ngân hàng hoặc chữ ký số pháp lý. TCP hiện chưa mã hóa TLS, chỉ chạy localhost hoặc LAN tin cậy. Không bảo đảm ảnh thực tế, GPS, tải ảnh hoặc xuất hợp đồng PDF. Cần đánh giá bảo mật, kiểm thử phân quyền và triển khai thực tế trước khi sử dụng dữ liệu thật.

## 12. Nhóm thực hiện và tiến độ V3

Nhóm gồm Trần Nam Phương, Hồ Ngọc Quỳnh Anh, Đức, Bùi Ngọc Thịnh và Thư. Chi tiết phân công xem `docs/phan_cong.md` và lịch sử Pull Request.

| Nhiệm vụ V3 | Phụ trách theo kế hoạch | Trạng thái |
|---|---|---|
| 1. TCP Network Core | Thịnh | Đã merge (#16) |
| 2. Professional Server UI | Thịnh | Đã merge (#17) |
| 3. Monitoring, Logging, UI và nghiệp vụ | Thịnh | Đã merge (#18) |
| 4. Log Export | Phương | Đã merge (#19) |
| 5. Testing & Release | Phương | Hoàn thiện tài liệu, nghiệm thu và phát hành |
