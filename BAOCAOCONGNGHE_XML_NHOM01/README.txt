BÀI TẬP LỚN XML - Hệ thống quản lý dịch vụ vận tải hành khách đường thủy nội địa
Website "Sóng Xanh Ferry" - ASP.NET Core 8 (Razor Pages)
Sinh viên: Lê Vinh - MSV 2415053122148 - Lớp học phần 126TCNX02 - GV: Huỳnh Nhật Nam

CÁCH CHẠY
1. Mở SongXanhFerry.sln bằng Visual Studio 2022 (cần .NET 8 SDK).
2. Nhấn F5 (hoặc dotnet run trong thư mục SongXanhFerry) -> http://localhost:5080
3. Không cần SQL Server vẫn chạy được (dùng dữ liệu XML trong thư mục Data).
   Muốn dùng CSDL: chỉnh chuỗi kết nối trong Quản trị > Cấu hình kết nối, rồi chạy
   Data/Sql/01_SqlServer_TaoCSDL.sql (hoặc bài BT12 Câu 1) và 02_MySQL_TaoCSDL.sql.
4. Khu quản trị (12 bài tập): http://localhost:5080/Admin  -> cần đăng nhập
   Tài khoản: admin   Mật khẩu: Admin@2026

CHAY DUNG CHUNG TRONG MANG LAN
  Chuot phai ChayLAN.bat -> Run as administrator; gui dia chi hien ra (vi du http://192.168.1.10:5084)
  cho cac may khac. Chi tiet va cach xu ly loi: xem HuongDanLAN.txt

--- Bổ sung ---
- Lược đồ XSD: SongXanhFerry/Data/Xsd/*.xsd (Ben, Tau, Tuyen, KhachHang, ChuyenTau, Ve); trang kiểm tra: /Admin/Xsd.
- Chạy cho nhiều máy dùng chung (LAN): xem HuongDanLAN.txt, chạy ChayLAN.bat.
