using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages
{
    public class DayChip { public DateTime Date; public int Count; public bool On; }

    public class TimModel : PageModel
    {
        public SearchFormVm Form;
        public List<TripInfo> Trips = new List<TripInfo>();
        public List<DateTime> NextDates = new List<DateTime>();
        public List<DayChip> Strip = new List<DayChip>();
        public string TenDi = "", TenDen = "", Error = "", Note = "";
        public DateTime Ngay;
        public int Sl = 1;
        public bool Valid;

        public void OnGet(string di, string den, string ngay, int? sl)
        {
            ScheduleService.EnsureHorizon();
            DataSet ds = Ferry.LoadTripData();
            DateTime now = DateTime.Now;
            Sl = Math.Max(1, Math.Min(AppInfo.MaxSeats, sl ?? 1));

            DateTime d;
            bool parsed = DateTime.TryParseExact(ngay ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d);
            if (!parsed) d = DateTime.Today;
            if (d.Date < DateTime.Today) { d = DateTime.Today; Note = "Ngày đã chọn đã qua nên hệ thống hiển thị chuyến của hôm nay."; }
            Ngay = d.Date;

            Form = SearchFormVm.Create(ds, di, den, Ngay.ToString("yyyy-MM-dd"), Sl);
            Dictionary<string, string> ben = ds.Tables["Ben"].AsEnumerable().ToDictionary(r => Val.Str(r["MaBen"]).Trim(), r => Val.Str(r["TenBen"]));
            if (string.IsNullOrEmpty(di) || string.IsNullOrEmpty(den) || !ben.ContainsKey(di) || !ben.ContainsKey(den)) { Error = "Vui lòng chọn nơi đi và nơi đến."; return; }
            if (di == den) { Error = "Nơi đi và nơi đến phải khác nhau."; return; }
            Valid = true;
            TenDi = ben[di]; TenDen = ben[den];

            List<TripInfo> all = Ferry.BuildTrips(ds, now);
            Trips = Ferry.Search(all, di, den, Ngay);
            if (Trips.Count == 0 || Trips.All(t => t.Status == "Tạm dừng" || t.Status == "Đã đóng bán"))
                NextDates = Ferry.UpcomingDates(all, di, den, Ngay.AddDays(1), 6);

            // dải ngày: 2 ngày trước (không trước hôm nay) đến 5 ngày sau
            DateTime start = Ngay.AddDays(-2) < DateTime.Today ? DateTime.Today : Ngay.AddDays(-2);
            for (int i = 0; i < 8; i++)
            {
                DateTime x = start.AddDays(i);
                Strip.Add(new DayChip { Date = x, On = x == Ngay, Count = all.Count(t => t.MaBenDi == di && t.MaBenDen == den && t.Ngay == x && t.Status != "Tạm dừng") });
            }
        }

        public static string Thu(DateTime d)
        {
            string[] n = { "Chủ nhật", "Thứ hai", "Thứ ba", "Thứ tư", "Thứ năm", "Thứ sáu", "Thứ bảy" };
            return n[(int)d.DayOfWeek];
        }
    }
}
