using System.Data;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages.Admin
{
    /// <summary>Bài tập 4: nhãn lklxml2sqlserver + chuyển dữ liệu từ XML vào các bảng của SQL Server.</summary>
    public class Bt04Model : AdminPage
    {
        public string Label = "Chưa chuyển dữ liệu.";
        public bool Done;
        public string Log = "";
        public List<(string Ten, int Xml, int Sql)> Counts = new List<(string, int, int)>();
        public string SqlInfo = "";

        void Info()
        {
            bool db; string m;
            Db.TestSql(out m, out db); SqlInfo = m;
            foreach (TableDef d in Schema.All)
            {
                int x = 0, s = -1;
                try { lock (Repo.XmlLock) x = XmlService.LoadTable(d).Rows.Count; } catch { x = -1; }
                if (db) try { s = Db.SqlCount(d.Name); } catch { s = -1; }
                Counts.Add((d.Name, x, s));
            }
        }

        public void OnGet() { Flash(); Info(); }

        public IActionResult OnPostChuyen()
        {
            StringBuilder log = new StringBuilder();
            bool update = F("capnhat") == "1";
            try
            {
                // 1) kiểm tra toàn bộ dữ liệu XML trước khi ghi
                Dictionary<string, DataTable> src = new Dictionary<string, DataTable>();
                foreach (TableDef d in Schema.All)
                {
                    DataTable dt; lock (Repo.XmlLock) dt = XmlService.LoadTable(d);
                    string[] errs = Validator.CheckTable(d, dt);
                    var bad = errs.Select((e, i) => new { e, i }).Where(x => x.e.Length > 0).ToList();
                    if (bad.Count > 0)
                    {
                        Label = "lklxml2sqlserver: dừng - dữ liệu XML có lỗi.";
                        Err = d.Name + ".xml có " + bad.Count + " dòng lỗi, ví dụ dòng " + (bad[0].i + 1) + ": " + bad[0].e;
                        Info(); return Page();
                    }
                    src[d.Name] = dt;
                }
                // 2) ghi lần lượt từng bảng (bảng cha trước, bảng con sau)
                int ins = 0, upd = 0, skip = 0, fail = 0;
                foreach (TableDef d in Schema.All)
                {
                    SyncResult r = DataSync.UpsertToSqlServer(d, src[d.Name], update);
                    ins += r.Inserted; upd += r.Updated; skip += r.Skipped; fail += r.Failed;
                    log.AppendLine(d.Name.PadRight(10) + " → " + r.Summary);
                    foreach (string e in r.Errors.Take(3)) log.AppendLine("    ! " + e);
                }
                Repo.Reset();
                Done = fail == 0;
                Label = "lklxml2sqlserver: " + (fail == 0 ? "chuyển thành công" : "chuyển xong nhưng có " + fail + " lỗi") + " — thêm " + ins + ", cập nhật " + upd + ", bỏ qua " + skip + ".";
                if (fail == 0) Msg = "Đã chuyển dữ liệu từ XML vào SQL Server."; else Err = "Một số dòng không ghi được, xem nhật ký bên dưới.";
            }
            catch (Exception ex)
            {
                Label = "lklxml2sqlserver: không chuyển được.";
                Err = "Không ghi được vào SQL Server: " + ex.Message + " — hãy tạo CSDL ở BT12 Câu 1 trước.";
            }
            Log = log.ToString();
            Info();
            return Page();
        }
    }
}
