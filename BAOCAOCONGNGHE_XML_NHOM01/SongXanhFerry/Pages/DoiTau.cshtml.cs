using System.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages
{
    public class ShipRow { public string Ma, Ten, Loai, TienNghi, TrangThai, Img; public int Ghe, Nam; }

    public class DoiTauModel : PageModel
    {
        public List<ShipRow> Ships = new List<ShipRow>();

        public void OnGet()
        {
            DataTable t = Repo.Table(Schema.Tau);
            int i = 0;
            foreach (DataRow r in t.Rows)
            {
                string loai = Val.Str(r["LoaiTau"]);
                Ships.Add(new ShipRow
                {
                    Ma = Val.Str(r["MaTau"]), Ten = Val.Str(r["TenTau"]), Loai = loai,
                    Ghe = Val.Int(r["SoHang"]) * Val.Int(r["SoCot"]), Nam = Val.Int(r["NamDong"]),
                    TienNghi = Val.Str(r["TienNghi"]), TrangThai = Val.Str(r["TrangThai"]),
                    Img = loai == "Cano" ? "ship_cano.jpg" : (i++ % 2 == 0 ? "ship_a.jpg" : "ship_b.jpg")
                });
            }
        }
    }
}
