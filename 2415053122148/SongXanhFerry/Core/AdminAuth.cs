using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace SongXanhFerry.Core
{
    /// <summary>Đăng nhập khu quản trị: tài khoản quản trị viên, mật khẩu lưu dạng băm SHA-256, khóa tạm khi nhập sai nhiều lần.</summary>
    public static class AdminAuth
    {
        public const string Scheme = "AdminCookie";
        public const string User = "admin";
        // Mật khẩu mặc định: Admin@2026 (lưu dưới dạng băm, không lưu chữ thường)
        const int MaxFail = 5;
        static readonly TimeSpan Lock = TimeSpan.FromMinutes(5);
        static readonly ConcurrentDictionary<string, (int n, DateTime until)> fails = new ConcurrentDictionary<string, (int, DateTime)>();

        public static string Hash(string s)
        {
            using (SHA256 h = SHA256.Create())
                return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes("SXF|" + s))).Replace("-", "");
        }

        static string Stored { get { return Hash("Admin@2026"); } }

        public static bool Check(string user, string pass)
        {
            byte[] a = Encoding.UTF8.GetBytes(Hash(pass ?? ""));
            byte[] b = Encoding.UTF8.GetBytes(Stored);
            bool okPass = CryptographicOperations.FixedTimeEquals(a, b);
            return okPass & string.Equals((user ?? "").Trim(), User, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Số giây còn bị khóa (0 nếu không bị khóa).</summary>
        public static int LockedSeconds(string ip)
        {
            (int n, DateTime until) v;
            if (fails.TryGetValue(ip ?? "", out v) && v.n >= MaxFail && v.until > DateTime.UtcNow) return (int)(v.until - DateTime.UtcNow).TotalSeconds + 1;
            return 0;
        }

        public static int Fail(string ip)
        {
            var v = fails.AddOrUpdate(ip ?? "", (1, DateTime.UtcNow + Lock), (k, o) => (o.until < DateTime.UtcNow ? 1 : o.n + 1, DateTime.UtcNow + Lock));
            return Math.Max(0, MaxFail - v.n);
        }

        public static void Ok(string ip) { (int, DateTime) x; fails.TryRemove(ip ?? "", out x); }
    }
}
