using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Text;

namespace SongXanhFerry.Core
{
    public class SyncResult
    {
        public int Inserted, Updated, Skipped;
        public List<string> Errors = new List<string>();
        public int Failed { get { return Errors.Count; } }
        public string Summary
        {
            get
            {
                return "Thêm mới: " + Inserted + " | Cập nhật: " + Updated + " | Bỏ qua: " + Skipped + " | Lỗi: " + Failed;
            }
        }
    }

    /// <summary>Ghi dữ liệu từ DataTable (đọc từ XML) vào SQL Server theo kiểu thêm mới hoặc cập nhật.</summary>
    public static class DataSync
    {
        public static (string, object)[] BuildParams(TableDef def, DataRow row)
        {
            List<(string, object)> list = new List<(string, object)>();
            DataTable t = row.Table;
            foreach (Col c in def.Cols)
            {
                object raw = t.Columns.Contains(c.Name) ? row[c.Name] : null;
                object v;
                if (c.Kind == Kind.Int) v = Val.Int(raw);
                else if (c.Kind == Kind.Date) { string d = Val.Date(raw); v = d.Length == 0 ? null : d; }
                else
                {
                    string s = Val.Str(raw).Trim();
                    v = (s.Length == 0 && c.Nullable) ? null : s;
                }
                list.Add(("@" + c.Name, v));
            }
            return list.ToArray();
        }

        static string ValueExpr(Col c)
        {
            return c.Kind == Kind.Date ? "CONVERT(date,@" + c.Name + ",23)" : "@" + c.Name;
        }

        public static string UpdateSql(TableDef def)
        {
            StringBuilder sb = new StringBuilder("UPDATE " + def.Name + " SET ");
            bool first = true;
            foreach (Col c in def.Cols)
            {
                if (c.Name == def.Key) continue;
                if (!first) sb.Append(", ");
                sb.Append(c.Name + "=" + ValueExpr(c));
                first = false;
            }
            sb.Append(" WHERE " + def.Key + "=@" + def.Key);
            return sb.ToString();
        }

        public static string InsertSql(TableDef def)
        {
            List<string> names = new List<string>(), vals = new List<string>();
            foreach (Col c in def.Cols) { names.Add(c.Name); vals.Add(ValueExpr(c)); }
            return "INSERT INTO " + def.Name + "(" + string.Join(",", names) + ") VALUES(" + string.Join(",", vals) + ")";
        }

        /// <summary>Thêm mới các dòng chưa có; dòng đã có thì cập nhật (updateExisting) hoặc bỏ qua.</summary>
        public static SyncResult UpsertToSqlServer(TableDef def, DataTable src, bool updateExisting)
        {
            SyncResult res = new SyncResult();
            string existsSql = "SELECT COUNT(1) FROM " + def.Name + " WHERE " + def.Key + "=@k";
            string upd = UpdateSql(def), ins = InsertSql(def);
            using (DbConnection c = Db.Sql())
            using (DbTransaction tx = c.BeginTransaction())
            {
                foreach (DataRow row in src.Rows)
                {
                    string key = Val.Str(src.Columns.Contains(def.Key) ? row[def.Key] : null).Trim();
                    try
                    {
                        if (key.Length == 0) throw new Exception("Thiếu giá trị khóa " + def.Key);
                        bool exists = Val.Int(Db.Scalar(c, tx, existsSql, ("@k", key))) > 0;
                        (string, object)[] ps = BuildParams(def, row);
                        if (exists)
                        {
                            if (updateExisting) { Db.Exec(c, tx, upd, ps); res.Updated++; }
                            else res.Skipped++;
                        }
                        else { Db.Exec(c, tx, ins, ps); res.Inserted++; }
                    }
                    catch (Exception ex)
                    {
                        res.Errors.Add(def.Name + " [" + key + "]: " + ex.Message);
                    }
                }
                tx.Commit();
            }
            return res;
        }
    }
}
