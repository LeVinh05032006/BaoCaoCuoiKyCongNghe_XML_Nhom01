using System.Data;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages.Admin
{
    /// <summary>Bài tập 12: Câu 1 tạo CSDL + dữ liệu mẫu; Câu 2 LINQ to XML xuất báo cáo; Câu 3 XSLT chuyển báo cáo sang HTML.</summary>
    public class Bt12Model : AdminPage
    {
        const string XmlName = "BaoCaoDoanhThu.xml", HtmlName = "BaoCaoDoanhThu.html";
        public int Tab = 1;
        public string SqlScript = "", MySqlScript = "", XmlText = "", Html = "", SqlInfo = "", MyInfo = "";
        public bool SqlOk, SqlDb, MyOk, CoXml, CoHtml;
        public List<(string Ten, int Sql)> Counts = new List<(string, int)>();
        public DataTable Tong;

        static string ScriptPath(string n) { return AppConfig.DataFile(System.IO.Path.Combine("Sql", n)); }

        static string Head(string path, int lines)
        {
            if (!System.IO.File.Exists(path)) return "(không tìm thấy " + path + ")";
            string[] l = System.IO.File.ReadAllLines(path);
            return string.Join("\n", l.Take(lines)) + (l.Length > lines ? "\n... (" + (l.Length - lines) + " dòng nữa trong file)" : "");
        }

        public void OnGet(int? tab)
        {
            Flash();
            Tab = tab.HasValue && tab.Value >= 1 && tab.Value <= 3 ? tab.Value : 1;
            SqlOk = Db.TestSql(out SqlInfo, out SqlDb);
            MyOk = Db.TestMy(out MyInfo);
            if (SqlOk && SqlDb)
                foreach (TableDef d in Schema.All)
                    try { Counts.Add((d.Name, Db.SqlCount(d.Name))); } catch { Counts.Add((d.Name, -1)); }
            SqlScript = Head(ScriptPath("01_SqlServer_TaoCSDL.sql"), 70);
            MySqlScript = Head(ScriptPath("02_MySQL_TaoCSDL.sql"), 40);
            string px = System.IO.Path.Combine(ExportDir, XmlName), ph = System.IO.Path.Combine(ExportDir, HtmlName);
            if (System.IO.File.Exists(px))
            {
                try { XDocument x = XDocument.Load(px); XmlText = Pretty(x, 120); CoXml = true; Tong = Tom(x); } catch { }
            }
            if (System.IO.File.Exists(ph)) { Html = System.IO.File.ReadAllText(ph); CoHtml = true; }
        }

        static DataTable Tom(XDocument x)
        {
            DataTable t = new DataTable();
            t.Columns.Add("Tuyến", typeof(string)); t.Columns.Add("Số chuyến", typeof(int)); t.Columns.Add("Vé đã bán", typeof(int)); t.Columns.Add("Doanh thu (đ)", typeof(int));
            foreach (XElement e in x.Root.Elements("Tuyen"))
                t.Rows.Add((string)e.Element("TenTuyen"), Val.Int((string)e.Element("SoChuyen")), Val.Int((string)e.Element("SoVeDaBan")), Val.Int((string)e.Element("DoanhThu")));
            return t;
        }

        // ---- Câu 1 ----
        public IActionResult OnPostTaoSql()
        {
            try
            {
                string f = ScriptPath("01_SqlServer_TaoCSDL.sql");
                if (!System.IO.File.Exists(f)) return Back(null, "Không tìm thấy " + f, new { tab = 1 });
                int n = Db.RunSqlServerScript(f);
                Repo.Reset();
                return Back("Đã chạy " + n + " khối lệnh: tạo CSDL " + AppConfig.SqlDatabase + ", các bảng, khóa ngoại và dữ liệu mẫu. Website sẽ dùng SQL Server từ bây giờ.", null, new { tab = 1 });
            }
            catch (Exception ex) { return Back(null, "Không tạo được CSDL SQL Server: " + ex.Message, new { tab = 1 }); }
        }

        public IActionResult OnPostTaoMy()
        {
            try
            {
                string f = ScriptPath("02_MySQL_TaoCSDL.sql");
                if (!System.IO.File.Exists(f)) return Back(null, "Không tìm thấy " + f, new { tab = 1 });
                int n = Db.RunMySqlScript(f);
                return Back("Đã chạy " + n + " câu lệnh: tạo CSDL " + AppConfig.MySqlDatabase + " trên MySQL và nạp dữ liệu mẫu.", null, new { tab = 1 });
            }
            catch (Exception ex) { return Back(null, "Không tạo được CSDL MySQL: " + ex.Message, new { tab = 1 }); }
        }

        // ---- Câu 2 ----
        public IActionResult OnPostBaoCao()
        {
            try
            {
                DataSet ds = Repo.Snapshot(Schema.Tuyen, Schema.Tau, Schema.ChuyenTau, Schema.Ve);
                XDocument x = ReportBuilder.Build(ds);
                XmlService.Save(x, System.IO.Path.Combine(ExportDir, XmlName));
                string ph = System.IO.Path.Combine(ExportDir, HtmlName);
                if (System.IO.File.Exists(ph)) System.IO.File.Delete(ph);
                return Back("Đã dùng LINQ to XML tạo " + XmlName + " (nguồn dữ liệu: " + Repo.ModeText + ").", null, new { tab = 2 });
            }
            catch (Exception ex) { return Back(null, "Không tạo được báo cáo: " + ex.Message, new { tab = 2 }); }
        }

        // ---- Câu 3 ----
        public IActionResult OnPostHtml()
        {
            try
            {
                string px = System.IO.Path.Combine(ExportDir, XmlName);
                if (!System.IO.File.Exists(px)) return Back(null, "Chưa có file " + XmlName + ". Hãy làm Câu 2 trước.", new { tab = 3 });
                string html = XmlService.TransformToString(px, AppConfig.DataFile(System.IO.Path.Combine("Xslt", "BaoCaoDoanhThu.xslt")), null);
                System.IO.File.WriteAllText(System.IO.Path.Combine(ExportDir, HtmlName), html, new System.Text.UTF8Encoding(true));
                return Back("Đã chuyển " + XmlName + " sang " + HtmlName + " bằng XSLT.", null, new { tab = 3 });
            }
            catch (Exception ex) { return Back(null, "Không chuyển được bằng XSLT: " + ex.Message, new { tab = 3 }); }
        }
    }
}
