using System.Data;
using System.Xml;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages.Admin
{
    /// <summary>Lớp cơ sở cho các trang quản trị: thông báo (Post-Redirect-Get), đồng bộ SQL Server, lưu XML an toàn.</summary>
    public abstract class AdminPage : PageModel
    {
        public string Msg = "", Err = "";

        protected void Flash()
        {
            Msg = (TempData["m"] as string) ?? "";
            Err = (TempData["e"] as string) ?? "";
        }

        protected IActionResult Back(string msg, string err = null, object routeValues = null)
        {
            TempData["m"] = msg ?? "";
            TempData["e"] = err ?? "";
            return RedirectToPage(routeValues);
        }

        /// <summary>Giá trị form đã cắt khoảng trắng.</summary>
        protected string F(string name) { return (Request.Form[name].ToString() ?? "").Trim(); }

        public static string Esc(string s) { return System.Net.WebUtility.HtmlEncode(s ?? ""); }

        /// <summary>Lưu XmlDocument an toàn (ghi file tạm rồi thay thế).</summary>
        protected static void SaveXml(XmlDocument d, string fileName)
        {
            string path = AppConfig.DataFile(fileName);
            string tmp = path + ".tmp";
            d.Save(tmp);
            System.IO.File.Move(tmp, path, true);
        }

        /// <summary>Nếu website đang dùng SQL Server thì đẩy các dòng vừa sửa lên để hai nguồn dữ liệu luôn khớp nhau.</summary>
        protected static string Push(TableDef def, DataTable dt)
        {
            if (!Repo.UseSql) return "";
            try
            {
                SyncResult r = DataSync.UpsertToSqlServer(def, dt, true);
                return r.Failed == 0 ? " Đã đồng bộ lên SQL Server." : " SQL Server báo lỗi: " + string.Join("; ", r.Errors);
            }
            catch (Exception ex) { return " Chưa đồng bộ được lên SQL Server: " + ex.Message; }
        }

        protected static string DeleteSql(TableDef def, string key)
        {
            if (!Repo.UseSql) return "";
            try
            {
                Db.SqlExec("DELETE FROM " + def.Name + " WHERE " + def.Key + "=@k", ("@k", key));
                return " Đã xóa cả trên SQL Server.";
            }
            catch (Exception ex) { return " Chưa xóa được trên SQL Server: " + ex.Message; }
        }

        /// <summary>Danh sách mã đang có trong một file XML.</summary>
        protected static List<string> Keys(TableDef def)
        {
            lock (Repo.XmlLock)
                return XmlService.LoadTable(def).AsEnumerable().Select(r => Val.Str(r[def.Key])).ToList();
        }

        protected static string Pretty(System.Xml.Linq.XDocument d, int maxLines = 400)
        {
            string[] lines = d.ToString().Replace("\r\n", "\n").Split('\n');
            if (lines.Length <= maxLines) return string.Join("\n", lines);
            return string.Join("\n", lines.Take(maxLines)) + "\n... (còn " + (lines.Length - maxLines) + " dòng nữa)";
        }

        /// <summary>Thư mục Export (tạo nếu chưa có).</summary>
        public static string ExportDir
        {
            get { string d = System.IO.Path.Combine(AppConfig.DataDir, "Export"); System.IO.Directory.CreateDirectory(d); return d; }
        }
    }
}
