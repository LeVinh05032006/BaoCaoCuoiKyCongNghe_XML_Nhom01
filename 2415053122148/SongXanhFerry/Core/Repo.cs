using System.Data;
using System.Data.Common;

namespace SongXanhFerry.Core
{
    /// <summary>
    /// Nguồn dữ liệu của website. Chế độ Auto: dùng SQL Server khi kết nối được (và đã có CSDL),
    /// nếu không thì tự động chuyển sang đọc/ghi các file XML trong thư mục Data để website luôn chạy được.
    /// </summary>
    public static class Repo
    {
        /// <summary>Khóa dùng khi ghi file XML (chỉ một yêu cầu được ghi tại một thời điểm).</summary>
        public static readonly object XmlLock = new object();

        static readonly object gate = new object();
        static DateTime checkedAt = DateTime.MinValue;
        static bool sqlOk;
        static string sqlMessage = "";

        /// <summary>Có đang dùng SQL Server làm nguồn dữ liệu chính không.</summary>
        public static bool UseSql
        {
            get
            {
                if (AppConfig.NguonDuLieu == "Xml") return false;
                if (AppConfig.NguonDuLieu == "Sql") return true;
                lock (gate)
                {
                    if ((DateTime.Now - checkedAt).TotalSeconds > 20) Probe();
                    return sqlOk;
                }
            }
        }

        public static string ModeText { get { return UseSql ? "SQL Server" : "File XML"; } }
        public static string SqlMessage { get { return sqlMessage; } }

        /// <summary>Kiểm tra nhanh: kết nối được SQL Server và đã có đủ các bảng chưa.</summary>
        static void Probe()
        {
            checkedAt = DateTime.Now;
            try
            {
                using (DbConnection c = Db.Sql(false, 3))
                {
                    foreach (TableDef d in Schema.All) Db.Scalar(c, null, "SELECT COUNT(1) FROM dbo." + d.Name);
                }
                sqlOk = true;
                sqlMessage = "Đã kết nối SQL Server (" + AppConfig.SqlServer + ", CSDL " + AppConfig.SqlDatabase + ").";
            }
            catch (Exception ex)
            {
                sqlOk = false;
                sqlMessage = "Chưa dùng được SQL Server: " + ex.Message;
            }
        }

        /// <summary>Xóa kết quả kiểm tra để lần sau kiểm tra lại ngay (sau khi tạo CSDL hoặc đổi cấu hình).</summary>
        public static void Reset()
        {
            lock (gate) { checkedAt = DateTime.MinValue; }
        }

        /// <summary>Ghi nhận SQL Server vừa bị lỗi giữa chừng: chế độ Auto sẽ chuyển sang XML ở lần đọc kế tiếp.</summary>
        public static void MarkSqlFailed(Exception ex)
        {
            lock (gate) { sqlOk = false; sqlMessage = "Mất kết nối SQL Server: " + ex.Message; checkedAt = DateTime.Now; }
        }

        /// <summary>Đọc một bảng từ nguồn dữ liệu hiện tại (đã chuẩn hóa kiểu string/int).</summary>
        public static DataTable Table(TableDef def)
        {
            return Snapshot(def).Tables[def.Name].Copy();
        }

        /// <summary>Đọc nhiều bảng cùng lúc thành một DataSet, tất cả từ cùng một nguồn (SQL Server hoặc XML).</summary>
        public static DataSet Snapshot(params TableDef[] defs)
        {
            TableDef[] list = (defs == null || defs.Length == 0) ? Schema.All : defs;
            if (UseSql)
            {
                try
                {
                    DataSet ds = new DataSet("VanTaiThuy");
                    using (DbConnection c = Db.Sql())
                        foreach (TableDef d in list) ds.Tables.Add(XmlService.Normalize(Db.Table(c, d.Select(false)), d));
                    return ds;
                }
                catch (Exception ex)
                {
                    if (AppConfig.NguonDuLieu == "Sql") throw;
                    MarkSqlFailed(ex);
                }
            }
            DataSet xs = new DataSet("VanTaiThuy");
            lock (XmlLock)
                foreach (TableDef d in list) xs.Tables.Add(XmlService.LoadTable(d));
            return xs;
        }
    }
}
