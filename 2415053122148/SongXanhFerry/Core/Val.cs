using System;
using System.Globalization;
using System.Text;

namespace SongXanhFerry.Core
{
    /// <summary>Các hàm chuyển đổi giá trị dùng chung.</summary>
    public static class Val
    {
        public static readonly CultureInfo Vi = new CultureInfo("vi-VN");

        public static string Str(object v)
        {
            if (v == null || v == DBNull.Value) return "";
            byte[] b = v as byte[];
            if (b != null) return Encoding.UTF8.GetString(b);
            return Convert.ToString(v, CultureInfo.InvariantCulture) ?? "";
        }

        public static int Int(object v)
        {
            if (v == null || v == DBNull.Value) return 0;
            int r;
            if (v is int) return (int)v;
            if (int.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out r)) return r;
            decimal d;
            if (decimal.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out d)) return (int)d;
            return 0;
        }

        /// <summary>Chuẩn hóa ngày về chuỗi yyyy-MM-dd (rỗng nếu không hợp lệ).</summary>
        public static string Date(object v)
        {
            if (v == null || v == DBNull.Value) return "";
            if (v is DateTime) return ((DateTime)v).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string s = Convert.ToString(v, CultureInfo.InvariantCulture).Trim();
            if (s.Length == 0) return "";
            DateTime d;
            if (s.Length >= 10 && DateTime.TryParseExact(s.Substring(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return "";
        }

        public static DateTime ToDateTime(string yyyyMMdd, DateTime fallback)
        {
            DateTime d;
            if (DateTime.TryParseExact(yyyyMMdd ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return d;
            return fallback;
        }

        public static string Money(object v) { return Int(v).ToString("N0", Vi) + " đ"; }

        public static string ShowDate(string yyyyMMdd)
        {
            DateTime d;
            if (DateTime.TryParseExact(yyyyMMdd ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                return d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            return yyyyMMdd ?? "";
        }

        /// <summary>Ghép ngày yyyy-MM-dd và giờ HH:mm thành DateTime (không hợp lệ thì trả về false).</summary>
        public static bool TryDateTime(string ngay, string gio, out DateTime result)
        {
            result = DateTime.MinValue;
            DateTime d;
            if (!DateTime.TryParseExact(ngay ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) return false;
            TimeSpan t;
            if (!TimeSpan.TryParseExact(gio ?? "", @"hh\:mm", CultureInfo.InvariantCulture, out t)) return false;
            result = d.Date + t;
            return true;
        }

        /// <summary>Số nguyên đã làm tròn đến nghìn đồng (tính bằng số nguyên để không sai số).</summary>
        public static int RoundThousand(int v) { return ((v + 500) / 1000) * 1000; }

        /// <summary>Bỏ dấu tiếng Việt, đưa về chữ thường (dùng cho tìm kiếm).</summary>
        public static string NoAccent(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            string n = s.Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder();
            foreach (char c in n)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            }
            return sb.ToString().Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormC).ToLowerInvariant();
        }
    }
}
