using Microsoft.AspNetCore.Mvc;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages.Admin
{
    public class XsdModel : AdminPage
    {
        public List<XsdResult> Results = new List<XsdResult>();
        public string XsdText = "", XsdName = "";

        public void OnGet(string xem)
        {
            Flash();
            foreach (TableDef d in Schema.All) Results.Add(XsdService.ValidateData(d));
            // File mẫu có lỗi cố ý dùng cho BT10: cho thấy XSD bắt lỗi thế nào
            string imp = AppConfig.DataFile("KhachHang_Import.xml");
            if (System.IO.File.Exists(imp)) Results.Add(XsdService.ValidateFile(Schema.KhachHang, imp));
            TableDef x = Schema.Get(xem ?? "");
            if (x != null && System.IO.File.Exists(XsdService.XsdPath(x))) { XsdName = x.Name + ".xsd"; XsdText = System.IO.File.ReadAllText(XsdService.XsdPath(x)); }
        }
    }
}
