using System.Data;
using System.Data.Common;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages.Admin
{
    /// <summary>Bài tập 3: chuyển dữ liệu quan hệ (SQL Server) sang XML.</summary>
    public class Bt03Model : AdminPage
    {
        public string Preview = "", SavedFile = "", Table = "Tuyen", SqlInfo = "";
        public bool SqlOk;
        public List<(string Ten, int SoDong)> Counts = new List<(string, int)>();

        void Info()
        {
            bool db; string msg;
            SqlOk = Db.TestSql(out msg, out db) && db;
            SqlInfo = msg;
            if (SqlOk)
                foreach (TableDef d in Schema.All)
                    try { Counts.Add((d.Name, Db.SqlCount(d.Name))); } catch { Counts.Add((d.Name, -1)); }
        }

        public void OnGet()
        {
            Flash();
            Info();
        }

        public IActionResult OnPostXuat()
        {
            Info();
            try
            {
                string pick = F("bang");
                bool all = pick == "*";
                TableDef[] defs = all ? Schema.All : new[] { Schema.Get(pick) };
                if (defs[0] == null) { Err = "Bảng không hợp lệ."; return Page(); }
                if (!SqlOk) { Err = "Chưa kết nối được SQL Server hoặc chưa có CSDL. " + SqlInfo; return Page(); }
                bool overwrite = F("ghide") == "1";
                List<string> files = new List<string>();
                using (DbConnection c = Db.Sql())
                {
                    foreach (TableDef d in defs)
                    {
                        DataTable dt = XmlService.Normalize(Db.Table(c, d.Select(false)), d);
                        XDocument x = XmlService.TableToXml(dt, d);
                        string name = d.Name + ".xml";
                        XmlService.Save(x, System.IO.Path.Combine(ExportDir, name));
                        if (overwrite) lock (Repo.XmlLock) XmlService.Save(x, AppConfig.DataFile(d.XmlFile));
                        files.Add(name + " (" + dt.Rows.Count + " dòng)");
                        if (!all) Preview = Pretty(x, 80);
                    }
                }
                Table = pick;
                SavedFile = defs[0].Name + ".xml";
                Msg = "Đã xuất " + string.Join(", ", files) + " vào thư mục Data/Export" + (overwrite ? " và ghi đè file dữ liệu chính." : ".");
            }
            catch (Exception ex) { Err = "Không xuất được: " + ex.Message; }
            return Page();
        }
    }
}
