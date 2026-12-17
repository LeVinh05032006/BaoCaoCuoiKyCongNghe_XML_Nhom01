using System.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages
{
    public class RouteCard
    {
        public string Di, Den, Title, Desc, Img, Badge;
        public int FromPrice, Minutes, Km;
        public TripInfo Next;
    }

    public class IndexModel : PageModel
    {
        public SearchFormVm Form;
        public List<RouteCard> Cards = new List<RouteCard>();
        public List<TripInfo> Upcoming = new List<TripInfo>();
        public int StatTuyen, StatChuyen, StatTau, StatVe;

        public void OnGet()
        {
            ScheduleService.EnsureHorizon();
            DataSet ds = Ferry.LoadTripData();
            DateTime now = DateTime.Now;
            List<TripInfo> all = Ferry.BuildTrips(ds, now);
            Form = SearchFormVm.Create(ds, "BN01", "BN02", null, 1);

            string[][] defs = {
                new[] { "BN01", "BN02", "Sa Kỳ → Lý Sơn", "Đảo tỏi, Cổng Tò Vò, Hang Câu - chỉ 45 phút trên tàu cao tốc.", "dest_lyson.jpg", "Phổ biến nhất" },
                new[] { "BN02", "BN03", "Lý Sơn → Đảo Bé", "Bãi biển hoang sơ, nước trong vắt - cano đi và về trong ngày.", "dest_daobe.jpg", "Cano" },
                new[] { "BN04", "BN05", "Cửa Đại → Cù Lao Chàm", "Lặn ngắm san hô, khu dự trữ sinh quyển thế giới - 25 phút.", "dest_culaocham.jpg", "Hội An" } };
            foreach (string[] d in defs)
            {
                List<TripInfo> r = all.Where(t => t.MaBenDi == d[0] && t.MaBenDen == d[1]).ToList();
                if (r.Count == 0) continue;
                Cards.Add(new RouteCard
                {
                    Di = d[0], Den = d[1], Title = d[2], Desc = d[3], Img = d[4], Badge = d[5],
                    FromPrice = r.Min(t => t.Gia), Minutes = r[0].ThoiGian, Km = r[0].KhoangCach,
                    Next = r.Where(t => t.Status == "Mở bán").OrderBy(t => t.Depart).FirstOrDefault()
                });
            }

            Upcoming = all.Where(t => t.Depart > now && t.Status != "Tạm dừng").OrderBy(t => t.Depart).Take(8).ToList();
            StatTuyen = ds.Tables["Tuyen"].Rows.Count;
            StatChuyen = all.Count(t => t.Depart > now && t.Status != "Tạm dừng");
            StatTau = ds.Tables["Tau"].AsEnumerable().Count(r => Val.Str(r["TrangThai"]) == "Hoạt động");
            StatVe = ds.Tables["Ve"].AsEnumerable().Count(r => Val.Str(r["TrangThai"]) != Schema.Cancelled);
        }
    }
}
