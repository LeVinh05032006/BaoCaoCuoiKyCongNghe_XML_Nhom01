using Microsoft.AspNetCore.Mvc;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages.Admin
{
    /// <summary>Cấu hình kết nối SQL Server / MySQL và nguồn dữ liệu của website.</summary>
    public class CauHinhModel : AdminPage
    {
        public string SqlInfo = "", MyInfo = "";
        public bool SqlTested, MyTested, SqlOk, MyOk;

        public void OnGet() { Flash(); }

        void Apply()
        {
            string server = F("SqlServer"), db = F("SqlDatabase"), user = F("SqlUser");
            string mhost = F("MySqlHost"), mdb = F("MySqlDatabase"), muser = F("MySqlUser");
            int port;
            if (server.Length == 0 || db.Length == 0) throw new Exception("Tên máy chủ và tên CSDL SQL Server không được để trống.");
            if (!System.Text.RegularExpressions.Regex.IsMatch(db, @"^[A-Za-z0-9_]+$")) throw new Exception("Tên CSDL SQL Server chỉ gồm chữ, số và dấu gạch dưới.");
            if (!System.Text.RegularExpressions.Regex.IsMatch(mdb, @"^[A-Za-z0-9_]+$")) throw new Exception("Tên CSDL MySQL chỉ gồm chữ, số và dấu gạch dưới.");
            if (!int.TryParse(F("MySqlPort"), out port) || port < 1 || port > 65535) throw new Exception("Cổng MySQL không hợp lệ.");
            if (mhost.Length == 0) throw new Exception("Máy chủ MySQL không được để trống.");
            string nguon = F("NguonDuLieu");
            if (nguon != "Auto" && nguon != "Sql" && nguon != "Xml") throw new Exception("Nguồn dữ liệu không hợp lệ.");
            AppConfig.SqlServer = server; AppConfig.SqlDatabase = db; AppConfig.SqlWindowsAuth = F("SqlWindowsAuth") == "1"; AppConfig.SqlUser = user;
            if (F("SqlPassword").Length > 0) AppConfig.SqlPassword = Request.Form["SqlPassword"].ToString();
            AppConfig.MySqlHost = mhost; AppConfig.MySqlPort = port; AppConfig.MySqlDatabase = mdb; AppConfig.MySqlUser = muser;
            if (F("MySqlPassword").Length > 0) AppConfig.MySqlPassword = Request.Form["MySqlPassword"].ToString();
            AppConfig.NguonDuLieu = nguon;
        }

        public IActionResult OnPostLuu()
        {
            try { Apply(); AppConfig.Save(); Repo.Reset(); return Back("Đã lưu cấu hình (Data/config.xml)."); }
            catch (Exception ex) { return Back(null, ex.Message); }
        }

        public IActionResult OnPostThu()
        {
            try
            {
                Apply();
                bool db; SqlOk = Db.TestSql(out SqlInfo, out db); SqlTested = true;
                MyOk = Db.TestMy(out MyInfo); MyTested = true;
                Repo.Reset();
                Msg = "Đã kiểm tra kết nối bằng thông tin vừa nhập (chưa lưu — bấm “Lưu cấu hình” để giữ lại).";
            }
            catch (Exception ex) { Err = ex.Message; }
            return Page();
        }
    }
}
