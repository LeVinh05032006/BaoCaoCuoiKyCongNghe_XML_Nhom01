using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages.Admin
{
    /// <summary>Bài tập 7: chuyển XML sang HTML bằng XSLT (danh sách tuyến, tàu, khách hàng).</summary>
    public class Bt07Model : AdminPage
    {
        public string Bang = "Tuyen", SortBy = "", Order = "ascending", Html = "", FileName = "";
        public static readonly (string Ma, string Ten, string Xslt, TableDef Def)[] Bangs =
        {
            ("Tuyen", "Danh sách tuyến tàu", "DanhSachTuyen.xslt", Schema.Tuyen),
            ("Tau", "Danh sách tàu", "DanhSachTau.xslt", Schema.Tau),
            ("KhachHang", "Danh sách khách hàng", "DanhSachKhachHang.xslt", Schema.KhachHang),
        };

        public void OnGet(string bang, string sortBy, string order, string go, bool save)
        {
            Flash();
            var b = Bangs.FirstOrDefault(x => x.Ma == bang);
            if (b.Ma == null) b = Bangs[0];
            Bang = b.Ma;
            SortBy = b.Def.Find(sortBy ?? "") != null ? sortBy : b.Def.Cols[0].Name;
            Order = order == "descending" ? "descending" : "ascending";
            if (go == null && !save) return;
            try
            {
                string xml = AppConfig.DataFile(b.Def.XmlFile);
                string xslt = AppConfig.DataFile(System.IO.Path.Combine("Xslt", b.Xslt));
                var args = new Dictionary<string, object> { { "sortBy", SortBy }, { "order", Order } };
                lock (Repo.XmlLock) Html = XmlService.TransformToString(xml, xslt, args);
                if (save)
                {
                    FileName = b.Def.Name + ".html";
                    System.IO.File.WriteAllText(System.IO.Path.Combine(ExportDir, FileName), Html, new System.Text.UTF8Encoding(true));
                    Msg = "Đã lưu " + FileName + " vào Data/Export.";
                }
            }
            catch (Exception ex) { Err = "Không chuyển được bằng XSLT: " + ex.Message; }
        }
    }
}
