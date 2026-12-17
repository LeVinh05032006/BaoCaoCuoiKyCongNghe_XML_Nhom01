using System.Data;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages.Admin
{
    public class IndexModel : AdminPage
    {
        public int Tuyen, TauHD, ChuyenHomNay, VeDaBan, VeChuaTT;
        public long DoanhThu;
        public List<(string Ten, long Tien, int Ve)> TheoTuyen = new List<(string, long, int)>();
        public List<TripInfo> SapChay = new List<TripInfo>();
        public string Loi = "";
        public List<string> LanUrls = new List<string>();
        public int Port;
        public bool Local;

        public void OnGet()
        {
            Flash();
            Port = Request.Host.Port ?? 80;
            LanUrls = LanInfo.Urls(Port);
            Local = LanInfo.IsLocal(HttpContext);
            try
            {
                var ds = Repo.Snapshot();
                var ve = ds.Tables["Ve"].AsEnumerable().ToList();
                var chuyen = ds.Tables["ChuyenTau"].AsEnumerable().ToList();
                var tuyen = ds.Tables["Tuyen"].AsEnumerable().ToList();
                Tuyen = tuyen.Count;
                TauHD = ds.Tables["Tau"].AsEnumerable().Count(r => Val.Str(r["TrangThai"]) == "Hoạt động");
                ChuyenHomNay = chuyen.Count(r => Val.Str(r["NgayKhoiHanh"]) == DateTime.Today.ToString("yyyy-MM-dd"));
                var paid = ve.Where(r => Val.Str(r["TrangThai"]) == Schema.Paid).ToList();
                VeDaBan = paid.Count;
                VeChuaTT = ve.Count(r => Val.Str(r["TrangThai"]) == Schema.Booked);
                DoanhThu = paid.Sum(r => (long)Val.Int(r["GiaBan"]));
                var tuyenOfTrip = chuyen.ToDictionary(r => Val.Str(r["MaChuyen"]), r => Val.Str(r["MaTuyen"]));
                foreach (var t in tuyen)
                {
                    string ma = Val.Str(t["MaTuyen"]);
                    var vt = paid.Where(v => tuyenOfTrip.ContainsKey(Val.Str(v["MaChuyen"])) && tuyenOfTrip[Val.Str(v["MaChuyen"])] == ma).ToList();
                    TheoTuyen.Add((Val.Str(t["TenTuyen"]), vt.Sum(v => (long)Val.Int(v["GiaBan"])), vt.Count));
                }
                TheoTuyen = TheoTuyen.OrderByDescending(x => x.Tien).ToList();
                SapChay = Ferry.BuildTrips(ds, DateTime.Now).Where(t => t.Depart >= DateTime.Now).OrderBy(t => t.Depart).Take(8).ToList();
            }
            catch (Exception ex) { Loi = ex.Message; }
        }
    }
}
