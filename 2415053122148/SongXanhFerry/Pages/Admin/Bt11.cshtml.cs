using System.Data;
using System.Text;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages.Admin
{
    /// <summary>Bài tập 11: đồng bộ dữ liệu MySQL → file XML → SQL Server.</summary>
    public class Bt11Model : AdminPage
    {
        public string Log = "", MyInfo = "", SqlInfo = "";
        public bool MyOk, SqlOk;

        void Info()
        {
            MyOk = Db.TestMy(out MyInfo);
            bool db; string m; SqlOk = Db.TestSql(out m, out db) && db; SqlInfo = m;
        }

        public void OnGet() { Flash(); Info(); }

        public IActionResult OnPostDongBo()
        {
            Info();
            StringBuilder log = new StringBuilder();
            try
            {
                if (!MyOk) { Err = "Chưa kết nối được MySQL. " + MyInfo; return Page(); }
                if (!SqlOk) { Err = "Chưa kết nối được SQL Server hoặc chưa có CSDL. " + SqlInfo; return Page(); }
                bool update = F("capnhat") == "1", ghide = F("ghide") == "1";
                int ins = 0, upd = 0, skip = 0, fail = 0;
                log.AppendLine("[" + DateTime.Now.ToString("HH:mm:ss") + "] Bắt đầu đồng bộ MySQL → XML → SQL Server");
                Dictionary<string, DataTable> tables = new Dictionary<string, DataTable>();
                // Bước 1: MySQL → XML
                foreach (TableDef d in Schema.All)
                {
                    DataTable dt = XmlService.Normalize(Db.MyTable(d.Select(true)), d);
                    string[] errs = Validator.CheckTable(d, dt);
                    int bad = errs.Count(e => e.Length > 0);
                    if (bad > 0) { Err = "Dữ liệu MySQL bảng " + d.Name + " có " + bad + " dòng không hợp lệ: " + errs.First(e => e.Length > 0); Log = log.ToString(); return Page(); }
                    XDocument x = XmlService.TableToXml(dt, d);
                    XmlService.Save(x, System.IO.Path.Combine(ExportDir, "Sync_" + d.Name + ".xml"));
                    if (ghide) lock (Repo.XmlLock) XmlService.Save(x, AppConfig.DataFile(d.XmlFile));
                    tables[d.Name] = dt;
                    log.AppendLine("  MySQL → XML  " + d.Name.PadRight(10) + dt.Rows.Count + " dòng");
                }
                // Bước 2: XML → SQL Server (bảng cha trước, bảng con sau)
                foreach (TableDef d in Schema.All)
                {
                    DataTable fromXml = XmlService.XmlToTable(XDocument.Load(System.IO.Path.Combine(ExportDir, "Sync_" + d.Name + ".xml")), d);
                    SyncResult r = DataSync.UpsertToSqlServer(d, fromXml, update);
                    ins += r.Inserted; upd += r.Updated; skip += r.Skipped; fail += r.Failed;
                    log.AppendLine("  XML → SQL    " + d.Name.PadRight(10) + r.Summary);
                    foreach (string e in r.Errors.Take(3)) log.AppendLine("      ! " + e);
                }
                Repo.Reset();
                log.AppendLine("[" + DateTime.Now.ToString("HH:mm:ss") + "] Xong: thêm " + ins + ", cập nhật " + upd + ", bỏ qua " + skip + ", lỗi " + fail);
                if (fail == 0) Msg = "Đồng bộ hoàn tất: thêm " + ins + ", cập nhật " + upd + ", bỏ qua " + skip + " dòng.";
                else Err = "Đồng bộ xong nhưng có " + fail + " dòng lỗi, xem nhật ký.";
            }
            catch (Exception ex) { Err = "Đồng bộ thất bại: " + ex.Message; log.AppendLine("LỖI: " + ex.Message); }
            Log = log.ToString();
            return Page();
        }
    }
}
