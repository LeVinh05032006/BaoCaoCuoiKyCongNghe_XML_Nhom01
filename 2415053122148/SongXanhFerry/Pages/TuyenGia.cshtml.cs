using System.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages
{
    public class TuyenRow
    {
        public string Ma, Ten, Di, Den, DiName, DenName;
        public int Km, Phut, MinGia, MaxGia, SoChuyen;
    }

    public class TuyenGiaModel : PageModel
    {
        public List<TuyenRow> Rows = new List<TuyenRow>();

        public void OnGet()
        {
            DataSet ds = Ferry.LoadTripData();
            List<TripInfo> all = Ferry.BuildTrips(ds, DateTime.Now);
            Dictionary<string, string> ben = ds.Tables["Ben"].AsEnumerable().ToDictionary(r => Val.Str(r["MaBen"]).Trim(), r => Val.Str(r["TenBen"]));
            foreach (DataRow t in ds.Tables["Tuyen"].Rows)
            {
                string ma = Val.Str(t["MaTuyen"]).Trim();
                List<TripInfo> list = all.Where(x => x.MaTuyen == ma).ToList();
                string a = Val.Str(t["MaBenDi"]).Trim(), b = Val.Str(t["MaBenDen"]).Trim();
                Rows.Add(new TuyenRow
                {
                    Ma = ma, Ten = Val.Str(t["TenTuyen"]), Di = a, Den = b,
                    DiName = ben.ContainsKey(a) ? ben[a] : a, DenName = ben.ContainsKey(b) ? ben[b] : b,
                    Km = Val.Int(t["KhoangCach"]), Phut = Val.Int(t["ThoiGian"]),
                    MinGia = list.Count > 0 ? list.Min(x => x.Gia) : 0, MaxGia = list.Count > 0 ? list.Max(x => x.Gia) : 0,
                    SoChuyen = list.Count(x => x.Depart > DateTime.Now && x.Status != "Tạm dừng")
                });
            }
        }
    }
}
