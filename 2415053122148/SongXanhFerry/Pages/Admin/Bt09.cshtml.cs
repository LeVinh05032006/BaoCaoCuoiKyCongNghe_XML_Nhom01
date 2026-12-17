using System.Data;
using System.Data.Common;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages.Admin
{
    /// <summary>Bài tập 9: chuyển dữ liệu từ MySQL sang XML.</summary>
    public class Bt09Model : AdminPage
    {
        public string Preview = "", SavedFile = "", Table = "Tuyen", MyInfo = "";
        public bool MyOk;
        public List<(string Ten, int SoDong)> Counts = new List<(string, int)>();

        void Info()
        {
            MyOk = Db.TestMy(out MyInfo);
            if (!MyOk) return;
            foreach (TableDef d in Schema.All)
                try { Counts.Add((d.Name, Val.Int(Db.MyTable("SELECT COUNT(*) FROM " + AppConfig.MySqlDatabase + "." + d.Name).Rows[0][0]))); }
                catch { Counts.Add((d.Name, -1)); }
        }

        public void OnGet() { Flash(); Info(); }

        public IActionResult OnPostTaoCsdl()
        {
            try
            {
                string f = AppConfig.DataFile(System.IO.Path.Combine("Sql", "02_MySQL_TaoCSDL.sql"));
                if (!System.IO.File.Exists(f)) return Back(null, "Không tìm thấy file " + f);
                int n = Db.RunMySqlScript(f);
                return Back("Đã chạy " + n + " câu lệnh: tạo CSDL " + AppConfig.MySqlDatabase + " và nạp dữ liệu mẫu trên MySQL.");
            }
            catch (Exception ex) { return Back(null, "Không tạo được CSDL MySQL: " + ex.Message); }
        }

        public IActionResult OnPostXuat()
        {
            Info();
            try
            {
                if (!MyOk) { Err = "Chưa kết nối được MySQL. " + MyInfo; return Page(); }
                string pick = F("bang");
                bool all = pick == "*";
                TableDef[] defs = all ? Schema.All : new[] { Schema.Get(pick) };
                if (defs[0] == null) { Err = "Bảng không hợp lệ."; return Page(); }
                List<string> files = new List<string>();
                foreach (TableDef d in defs)
                {
                    DataTable dt = XmlService.Normalize(Db.MyTable(d.Select(true)), d);
                    XDocument x = XmlService.TableToXml(dt, d);
                    string name = "MySQL_" + d.Name + ".xml";
                    XmlService.Save(x, System.IO.Path.Combine(ExportDir, name));
                    files.Add(name + " (" + dt.Rows.Count + " dòng)");
                    if (!all) { Preview = Pretty(x, 80); SavedFile = name; }
                }
                Table = pick;
                Msg = "Đã xuất " + string.Join(", ", files) + " vào Data/Export.";
            }
            catch (Exception ex) { Err = "Không xuất được: " + ex.Message + " — nếu chưa có CSDL MySQL hãy bấm “Tạo CSDL mẫu MySQL”."; }
            return Page();
        }
    }
}
