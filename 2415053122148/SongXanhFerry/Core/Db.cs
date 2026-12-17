using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.IO;
using System.Text;

namespace SongXanhFerry.Core
{
    /// <summary>Các hàm ADO.NET dùng chung cho SQL Server và MySQL.</summary>
    public static class Db
    {
        // ---------- Mở kết nối ----------
        public static DbConnection Sql(bool master = false, int timeout = 8)
        {
            DbConnection c = DbFactory.CreateSql(AppConfig.SqlConnString(master, timeout));
            c.Open();
            return c;
        }

        public static DbConnection My(bool withDb = true)
        {
            DbConnection c = DbFactory.CreateMy(AppConfig.MySqlConnString(withDb));
            c.Open();
            return c;
        }

        // ---------- Lệnh cơ bản ----------
        public static DbCommand Make(DbConnection c, string sql, DbTransaction tx, (string, object)[] ps)
        {
            DbCommand cmd = c.CreateCommand();
            cmd.CommandText = sql;
            cmd.CommandTimeout = 30;
            if (tx != null) cmd.Transaction = tx;
            if (ps != null)
            {
                foreach ((string, object) p in ps)
                {
                    DbParameter dp = cmd.CreateParameter();
                    dp.ParameterName = p.Item1;
                    dp.Value = p.Item2 ?? DBNull.Value;
                    cmd.Parameters.Add(dp);
                }
            }
            return cmd;
        }

        public static DataTable Table(DbConnection c, string sql, params (string, object)[] ps)
        {
            using (DbCommand cmd = Make(c, sql, null, ps))
            using (DbDataReader r = cmd.ExecuteReader())
            {
                DataTable dt = new DataTable();
                dt.Load(r);
                return dt;
            }
        }

        /// <summary>Đọc bảng trong một transaction đang mở.</summary>
        public static DataTable TableTx(DbConnection c, DbTransaction tx, string sql, params (string, object)[] ps)
        {
            using (DbCommand cmd = Make(c, sql, tx, ps))
            using (DbDataReader r = cmd.ExecuteReader())
            {
                DataTable dt = new DataTable();
                dt.Load(r);
                return dt;
            }
        }

        public static int Exec(DbConnection c, DbTransaction tx, string sql, params (string, object)[] ps)
        {
            using (DbCommand cmd = Make(c, sql, tx, ps)) return cmd.ExecuteNonQuery();
        }

        public static object Scalar(DbConnection c, DbTransaction tx, string sql, params (string, object)[] ps)
        {
            using (DbCommand cmd = Make(c, sql, tx, ps)) return cmd.ExecuteScalar();
        }

        // ---------- Tiện ích mở - chạy - đóng ----------
        public static DataTable SqlTable(string sql, params (string, object)[] ps)
        {
            using (DbConnection c = Sql()) return Table(c, sql, ps);
        }

        public static DataTable MyTable(string sql, params (string, object)[] ps)
        {
            using (DbConnection c = My()) return Table(c, sql, ps);
        }

        public static int SqlExec(string sql, params (string, object)[] ps)
        {
            using (DbConnection c = Sql()) return Exec(c, null, sql, ps);
        }

        public static object SqlScalar(string sql, params (string, object)[] ps)
        {
            using (DbConnection c = Sql()) return Scalar(c, null, sql, ps);
        }

        public static int SqlCount(string table)
        {
            return Val.Int(SqlScalar("SELECT COUNT(*) FROM " + table));
        }

        /// <summary>Kiểm tra kết nối tới SQL Server (kết nối vào master) và xem CSDL đã được tạo chưa.</summary>
        public static bool TestSql(out string message, out bool dbExists)
        {
            dbExists = false;
            try
            {
                using (DbConnection c = Sql(true))
                {
                    string ver = Val.Str(Scalar(c, null, "SELECT @@VERSION")).Replace("\n", " ").Replace("\r", " ").Replace("\t", " ");
                    object id = Scalar(c, null, "SELECT DB_ID(@d)", ("@d", AppConfig.SqlDatabase));
                    dbExists = id != null && id != DBNull.Value;
                    message = "Kết nối SQL Server thành công (" + (ver.Length > 40 ? ver.Substring(0, 40) : ver) + "). " +
                              "CSDL " + AppConfig.SqlDatabase + ": " + (dbExists ? "đã có." : "chưa tạo - hãy chạy Quản trị > BT12 Câu 1.");
                    return true;
                }
            }
            catch (Exception ex) { message = ex.Message; return false; }
        }

        public static bool TestMy(out string message)
        {
            try
            {
                using (DbConnection c = My(false))
                {
                    object v = Scalar(c, null, "SELECT VERSION()");
                    message = "Kết nối MySQL thành công. Phiên bản " + Val.Str(v);
                    return true;
                }
            }
            catch (Exception ex) { message = ex.Message; return false; }
        }

        // ---------- Chạy script .sql ----------
        /// <summary>Tách script SQL Server thành các batch theo dòng GO.</summary>
        public static List<string> SplitGo(string script)
        {
            List<string> list = new List<string>();
            StringBuilder cur = new StringBuilder();
            foreach (string raw in script.Replace("\r\n", "\n").Split('\n'))
            {
                if (raw.Trim().Equals("GO", StringComparison.OrdinalIgnoreCase))
                {
                    if (cur.ToString().Trim().Length > 0) list.Add(cur.ToString());
                    cur.Clear();
                }
                else cur.AppendLine(raw);
            }
            if (cur.ToString().Trim().Length > 0) list.Add(cur.ToString());
            return list;
        }

        /// <summary>Tách script MySQL theo dấu ; (bỏ qua ; nằm trong chuỗi '...' và dòng chú thích --).</summary>
        public static List<string> SplitSemicolon(string script)
        {
            StringBuilder clean = new StringBuilder();
            foreach (string raw in script.Replace("\r\n", "\n").Split('\n'))
            {
                if (raw.TrimStart().StartsWith("--")) continue;
                clean.Append(raw).Append('\n');
            }
            string s = clean.ToString();
            List<string> list = new List<string>();
            StringBuilder cur = new StringBuilder();
            bool inQuote = false;
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                if (inQuote)
                {
                    cur.Append(ch);
                    if (ch == '\\' && i + 1 < s.Length) { cur.Append(s[++i]); }
                    else if (ch == '\'')
                    {
                        if (i + 1 < s.Length && s[i + 1] == '\'') { cur.Append(s[++i]); }
                        else inQuote = false;
                    }
                }
                else if (ch == '\'') { inQuote = true; cur.Append(ch); }
                else if (ch == ';')
                {
                    if (cur.ToString().Trim().Length > 0) list.Add(cur.ToString().Trim());
                    cur.Clear();
                }
                else cur.Append(ch);
            }
            if (cur.ToString().Trim().Length > 0) list.Add(cur.ToString().Trim());
            return list;
        }

        /// <summary>Chạy file 01_SqlServer_TaoCSDL.sql: tạo CSDL, bảng và dữ liệu mẫu.</summary>
        public static int RunSqlServerScript(string file)
        {
            string text = File.ReadAllText(file, Encoding.UTF8);
            List<string> batches = SplitGo(text);
            using (DbConnection c = Sql(true))
            {
                foreach (string b in batches) Exec(c, null, b);
            }
            return batches.Count;
        }

        /// <summary>Chạy file 02_MySQL_TaoCSDL.sql.</summary>
        public static int RunMySqlScript(string file)
        {
            string text = File.ReadAllText(file, Encoding.UTF8);
            List<string> stmts = SplitSemicolon(text);
            using (DbConnection c = My(false))
            {
                foreach (string s in stmts) Exec(c, null, s);
            }
            return stmts.Count;
        }
    }
}
