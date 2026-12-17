using System.Globalization;
using System.Text;

namespace SongXanhFerry.Core
{
    /// <summary>Bản dịch tiếng Anh cho vé tàu (dành cho khách nước ngoài).</summary>
    public static class En
    {
        /// <summary>Bỏ dấu tiếng Việt nhưng giữ nguyên chữ hoa/thường.</summary>
        public static string Plain(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder();
            foreach (char c in s.Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            return sb.ToString().Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormC);
        }

        /// <summary>Cảng Sa Kỳ → "Sa Ky Port"; Bến Đảo Bé → "Dao Be Pier".</summary>
        public static string Port(string ten)
        {
            string t = (ten ?? "").Trim();
            if (t.StartsWith("Cảng ")) return Plain(t.Substring(5)) + " Port";
            if (t.StartsWith("Bến ")) return Plain(t.Substring(4)) + " Pier";
            return Plain(t);
        }

        public static string Route(string tuyen)
        {
            string[] p = (tuyen ?? "").Split(new[] { "→" }, StringSplitOptions.None);
            return string.Join(" → ", p.Select(x => Plain(x.Trim())));
        }

        public static string Vessel(string loai)
        {
            switch (loai) { case "Tàu cao tốc": return "High-speed ferry"; case "Tàu thường": return "Passenger ferry"; case "Cano": return "Speedboat"; default: return Plain(loai); }
        }

        public static string Passenger(string loai)
        {
            switch (loai) { case "Người lớn": return "Adult"; case "Trẻ em": return "Child"; case "Người cao tuổi": return "Senior"; default: return Plain(loai); }
        }

        public static string Status(string tt)
        {
            switch (tt) { case Schema.Paid: return "Paid"; case Schema.Booked: return "Reserved - pay at counter"; case Schema.Cancelled: return "Cancelled"; default: return Plain(tt); }
        }

        public static string Date(DateTime d) { return d.ToString("ddd, dd MMM yyyy", CultureInfo.InvariantCulture); }

        public static string Duration(int phut) { return phut + " min"; }

        public static string MaskPhone(string s)
        {
            s = (s ?? "").Trim();
            return s.Length >= 7 ? s.Substring(0, 4) + " *** " + s.Substring(s.Length - 3) : s;
        }
    }
}
