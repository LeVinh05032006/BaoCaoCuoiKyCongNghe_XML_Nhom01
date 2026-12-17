using System.Data;

namespace SongXanhFerry.Core
{
    public enum Kind { Text, Int, Date }

    public class Col
    {
        public string Name;
        public Kind Kind;
        public string Caption;
        public bool Nullable;      // cột cho phép NULL trong CSDL (rỗng trong XML => NULL)
        public Col(string name, Kind kind, string caption, bool nullable = false) { Name = name; Kind = kind; Caption = caption; Nullable = nullable; }
    }

    /// <summary>Mô tả một bảng: tên, khóa chính, các cột. Dùng chung cho SQL Server, MySQL và XML.</summary>
    public class TableDef
    {
        public string Name;
        public string Caption;
        public string Key;
        public string Prefix;
        public int Digits;
        public Col[] Cols;

        /// <summary>Tên phần tử gốc của file XML, ví dụ DanhSachTuyen.</summary>
        public string XmlRoot { get { return "DanhSach" + Name; } }
        public string XmlFile { get { return Name + ".xml"; } }

        /// <summary>Câu SELECT trả về ngày dạng yyyy-MM-dd để XML luôn sạch và dễ xử lý.</summary>
        public string Select(bool mysql)
        {
            List<string> parts = new List<string>();
            foreach (Col c in Cols)
            {
                if (c.Kind == Kind.Date)
                    parts.Add(mysql ? "DATE_FORMAT(" + c.Name + ",'%Y-%m-%d') AS " + c.Name
                                    : "CONVERT(varchar(10)," + c.Name + ",23) AS " + c.Name);
                else parts.Add(c.Name);
            }
            return "SELECT " + string.Join(", ", parts) + " FROM " + Name + " ORDER BY " + Key;
        }

        /// <summary>Tạo DataTable rỗng đúng kiểu (Text/Date = string, Int = int).</summary>
        public DataTable NewTable()
        {
            DataTable t = new DataTable(Name);
            foreach (Col c in Cols)
            {
                DataColumn dc = new DataColumn(c.Name, c.Kind == Kind.Int ? typeof(int) : typeof(string));
                if (c.Kind != Kind.Int) dc.DefaultValue = "";
                else dc.DefaultValue = 0;
                t.Columns.Add(dc);
            }
            return t;
        }

        public Col Find(string name) { return Cols.FirstOrDefault(c => c.Name == name); }
        public string[] ColNames { get { return Cols.Select(c => c.Name).ToArray(); } }

        /// <summary>Mã tiếp theo: lấy số lớn nhất đang có cộng 1, đệm số 0 cho đủ độ dài.</summary>
        public string NextCode(IEnumerable<string> existing)
        {
            int max = 0;
            foreach (string s in existing)
            {
                if (s != null && s.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
                {
                    int n;
                    if (int.TryParse(s.Substring(Prefix.Length), out n) && n > max) max = n;
                }
            }
            return Prefix + (max + 1).ToString().PadLeft(Digits, '0');
        }
    }

    public static class Schema
    {
        public static readonly string[] LoaiTau = { "Tàu cao tốc", "Tàu thường", "Cano" };
        public static readonly string[] TrangThaiTau = { "Hoạt động", "Bảo dưỡng" };
        public static readonly string[] TrangThaiChuyen = { "Mở bán", "Tạm dừng" };
        public static readonly string[] LoaiKhach = { "Người lớn", "Trẻ em", "Người cao tuổi" };
        public static readonly string[] TrangThaiVe = { "Đã thanh toán", "Đã đặt", "Đã hủy" };
        public static readonly string[] GioiTinh = { "Nam", "Nữ", "Khác" };

        public const string Paid = "Đã thanh toán";
        public const string Booked = "Đã đặt";
        public const string Cancelled = "Đã hủy";

        public static readonly TableDef Ben = new TableDef
        {
            Name = "Ben", Caption = "Bến tàu", Key = "MaBen", Prefix = "BN", Digits = 2,
            Cols = new[] {
                new Col("MaBen", Kind.Text, "Mã bến"), new Col("TenBen", Kind.Text, "Tên bến"),
                new Col("DiaChi", Kind.Text, "Địa chỉ", true), new Col("TinhThanh", Kind.Text, "Tỉnh/Thành", true),
                new Col("DienThoai", Kind.Text, "Điện thoại", true) }
        };

        public static readonly TableDef Tau = new TableDef
        {
            Name = "Tau", Caption = "Tàu", Key = "MaTau", Prefix = "TA", Digits = 2,
            Cols = new[] {
                new Col("MaTau", Kind.Text, "Mã tàu"), new Col("TenTau", Kind.Text, "Tên tàu"),
                new Col("LoaiTau", Kind.Text, "Loại tàu"), new Col("SoHang", Kind.Int, "Số hàng ghế"),
                new Col("SoCot", Kind.Int, "Số ghế/hàng"), new Col("NamDong", Kind.Int, "Năm đóng"),
                new Col("TienNghi", Kind.Text, "Tiện nghi", true), new Col("TrangThai", Kind.Text, "Trạng thái") }
        };

        public static readonly TableDef Tuyen = new TableDef
        {
            Name = "Tuyen", Caption = "Tuyến", Key = "MaTuyen", Prefix = "TU", Digits = 3,
            Cols = new[] {
                new Col("MaTuyen", Kind.Text, "Mã tuyến"), new Col("TenTuyen", Kind.Text, "Tên tuyến"),
                new Col("MaBenDi", Kind.Text, "Bến đi"), new Col("MaBenDen", Kind.Text, "Bến đến"),
                new Col("KhoangCach", Kind.Int, "Khoảng cách (km)"), new Col("ThoiGian", Kind.Int, "Thời gian (phút)"),
                new Col("MoTa", Kind.Text, "Mô tả", true) }
        };

        public static readonly TableDef KhachHang = new TableDef
        {
            Name = "KhachHang", Caption = "Khách hàng", Key = "MaKH", Prefix = "KH", Digits = 3,
            Cols = new[] {
                new Col("MaKH", Kind.Text, "Mã KH"), new Col("HoTen", Kind.Text, "Họ tên"),
                new Col("GioiTinh", Kind.Text, "Giới tính", true), new Col("NgaySinh", Kind.Date, "Ngày sinh", true),
                new Col("SoDienThoai", Kind.Text, "Số điện thoại", true), new Col("Email", Kind.Text, "Email", true),
                new Col("CCCD", Kind.Text, "CCCD", true), new Col("DiemTichLuy", Kind.Int, "Điểm tích lũy") }
        };

        public static readonly TableDef ChuyenTau = new TableDef
        {
            Name = "ChuyenTau", Caption = "Chuyến tàu", Key = "MaChuyen", Prefix = "CT", Digits = 4,
            Cols = new[] {
                new Col("MaChuyen", Kind.Text, "Mã chuyến"), new Col("MaTuyen", Kind.Text, "Mã tuyến"),
                new Col("MaTau", Kind.Text, "Mã tàu"), new Col("NgayKhoiHanh", Kind.Date, "Ngày khởi hành"),
                new Col("GioKhoiHanh", Kind.Text, "Giờ"), new Col("GiaVe", Kind.Int, "Giá vé"),
                new Col("TrangThai", Kind.Text, "Trạng thái") }
        };

        public static readonly TableDef Ve = new TableDef
        {
            Name = "Ve", Caption = "Vé", Key = "MaVe", Prefix = "VE", Digits = 4,
            Cols = new[] {
                new Col("MaVe", Kind.Text, "Mã vé"), new Col("MaChuyen", Kind.Text, "Mã chuyến"),
                new Col("MaKH", Kind.Text, "Mã KH", true), new Col("SoGhe", Kind.Text, "Ghế"),
                new Col("LoaiKhach", Kind.Text, "Loại khách"), new Col("GiaBan", Kind.Int, "Giá bán"),
                new Col("NgayDat", Kind.Date, "Ngày đặt"), new Col("TrangThai", Kind.Text, "Trạng thái") }
        };

        /// <summary>Thứ tự an toàn khi INSERT (bảng cha trước, bảng con sau).</summary>
        public static readonly TableDef[] All = { Ben, Tau, Tuyen, KhachHang, ChuyenTau, Ve };

        public static TableDef Get(string name)
        {
            return All.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
        }
    }
}
