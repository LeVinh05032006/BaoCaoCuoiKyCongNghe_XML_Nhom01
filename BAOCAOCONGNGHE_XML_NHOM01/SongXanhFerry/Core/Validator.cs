using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;

namespace SongXanhFerry.Core
{
    /// <summary>Kiểm tra dữ liệu một dòng theo quy tắc nghiệp vụ của từng bảng (dùng ở BT1, BT2, BT5, BT10).</summary>
    public static class Validator
    {
        static readonly Regex Phone = new Regex(@"^0\d{9}$");
        static readonly Regex Cccd = new Regex(@"^(\d{9}|\d{12})$");
        static readonly Regex Mail = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        static readonly Regex Time = new Regex(@"^([01]\d|2[0-3]):[0-5]\d$");
        static readonly Regex Seat = new Regex(@"^[A-Z]\d{1,2}$");

        /// <summary>Kiểm tra một dòng DataRow. Trả về chuỗi rỗng nếu hợp lệ, ngược lại là mô tả lỗi.</summary>
        public static string Check(TableDef def, DataRow row)
        {
            return Check(def, delegate (string col) { return row.Table.Columns.Contains(col) ? Val.Str(row[col]) : ""; });
        }

        /// <summary>Kiểm tra theo hàm lấy giá trị (dạng chuỗi) của từng cột.</summary>
        public static string Check(TableDef def, Func<string, string> get)
        {
            Func<string, string> g = delegate (string c) { return (get(c) ?? "").Trim(); };
            string key = g(def.Key);
            if (key.Length == 0) return "Thiếu mã (" + def.Key + ").";
            if (!Regex.IsMatch(key, "^" + def.Prefix + @"\d+$", RegexOptions.IgnoreCase))
                return "Mã " + def.Key + " phải có dạng " + def.Prefix + "001 (tiền tố " + def.Prefix + " + số).";
            if (key.Length > 10) return "Mã quá dài (tối đa 10 ký tự).";

            foreach (Col c in def.Cols)
            {
                string v = g(c.Name);
                if (c.Kind == Kind.Int)
                {
                    int n;
                    if (v.Length == 0 || !int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
                        return c.Caption + " phải là số nguyên.";
                    if (n < 0) return c.Caption + " không được âm.";
                }
                else if (c.Kind == Kind.Date)
                {
                    DateTime d;
                    if (v.Length == 0) { if (!c.Nullable) return c.Caption + " không được để trống."; }
                    else if (!DateTime.TryParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                        return c.Caption + " không đúng định dạng ngày (yyyy-MM-dd).";
                }
                else if (!c.Nullable && v.Length == 0) return c.Caption + " không được để trống.";
            }

            switch (def.Name)
            {
                case "Ben":
                    break;
                case "Tau":
                    if (!Schema.LoaiTau.Contains(g("LoaiTau"))) return "Loại tàu phải là: " + string.Join(", ", Schema.LoaiTau) + ".";
                    if (!Schema.TrangThaiTau.Contains(g("TrangThai"))) return "Trạng thái tàu phải là: " + string.Join(", ", Schema.TrangThaiTau) + ".";
                    if (Val.Int(g("SoHang")) < 1 || Val.Int(g("SoHang")) > 26) return "Số hàng ghế phải từ 1 đến 26.";
                    if (Val.Int(g("SoCot")) < 2 || Val.Int(g("SoCot")) > 10) return "Số ghế mỗi hàng phải từ 2 đến 10.";
                    if (Val.Int(g("NamDong")) < 1950 || Val.Int(g("NamDong")) > 2100) return "Năm đóng không hợp lệ.";
                    break;
                case "Tuyen":
                    if (g("MaBenDi") == g("MaBenDen")) return "Bến đi và bến đến phải khác nhau.";
                    if (Val.Int(g("KhoangCach")) <= 0) return "Khoảng cách phải lớn hơn 0.";
                    if (Val.Int(g("ThoiGian")) <= 0) return "Thời gian chạy phải lớn hơn 0 phút.";
                    break;
                case "KhachHang":
                    if (g("SoDienThoai").Length > 0 && !Phone.IsMatch(g("SoDienThoai"))) return "Số điện thoại phải gồm 10 chữ số, bắt đầu bằng 0.";
                    if (g("Email").Length > 0 && !Mail.IsMatch(g("Email"))) return "Email không đúng định dạng.";
                    if (g("CCCD").Length > 0 && !Cccd.IsMatch(g("CCCD"))) return "CCCD phải gồm 9 hoặc 12 chữ số.";
                    if (g("GioiTinh").Length > 0 && !Schema.GioiTinh.Contains(g("GioiTinh"))) return "Giới tính phải là Nam, Nữ hoặc Khác.";
                    if (g("NgaySinh").Length > 0 && Val.ToDateTime(g("NgaySinh"), DateTime.MaxValue) > DateTime.Today) return "Ngày sinh không được ở tương lai.";
                    break;
                case "ChuyenTau":
                    if (!Time.IsMatch(g("GioKhoiHanh"))) return "Giờ khởi hành phải có dạng HH:mm (ví dụ 06:30).";
                    if (Val.Int(g("GiaVe")) <= 0) return "Giá vé phải lớn hơn 0.";
                    if (!Schema.TrangThaiChuyen.Contains(g("TrangThai"))) return "Trạng thái chuyến phải là: " + string.Join(", ", Schema.TrangThaiChuyen) + ".";
                    break;
                case "Ve":
                    if (!Seat.IsMatch(g("SoGhe"))) return "Số ghế phải có dạng A1, B12...";
                    if (!Schema.LoaiKhach.Contains(g("LoaiKhach"))) return "Loại khách phải là: " + string.Join(", ", Schema.LoaiKhach) + ".";
                    if (!Schema.TrangThaiVe.Contains(g("TrangThai"))) return "Trạng thái vé phải là: " + string.Join(", ", Schema.TrangThaiVe) + ".";
                    break;
            }
            return "";
        }

        /// <summary>Kiểm tra cả bảng, thêm kiểm tra trùng khóa và trùng ghế (Ve). Trả về danh sách lỗi theo dòng (null = hợp lệ).</summary>
        public static string[] CheckTable(TableDef def, DataTable dt)
        {
            string[] res = new string[dt.Rows.Count];
            HashSet<string> keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> seats = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                DataRow r = dt.Rows[i];
                string err = Check(def, r);
                string key = Val.Str(r[def.Key]).Trim();
                if (err.Length == 0 && !keys.Add(key)) err = "Trùng mã " + key + " trong file.";
                if (err.Length == 0 && def.Name == "Ve" && Val.Str(r["TrangThai"]) != Schema.Cancelled)
                {
                    string sk = Val.Str(r["MaChuyen"]).Trim() + "|" + Val.Str(r["SoGhe"]).Trim();
                    if (!seats.Add(sk)) err = "Trùng ghế " + Val.Str(r["SoGhe"]) + " trên chuyến " + Val.Str(r["MaChuyen"]) + ".";
                }
                res[i] = err;
            }
            return res;
        }
    }
}
