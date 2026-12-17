using System.Data;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages
{
    public class ChonGheModel : PageModel
    {
        public TripInfo Trip;
        public HashSet<string> Taken = new HashSet<string>();
        public string Error = "";
        public int Sl = 1;

        [BindProperty] public string Ma { get; set; }
        [BindProperty] public string Ghe { get; set; }       // dạng A1:Người lớn|A2:Trẻ em
        [BindProperty] public string HoTen { get; set; }
        [BindProperty] public string Sdt { get; set; }
        [BindProperty] public string Email { get; set; }
        [BindProperty] public string Cccd { get; set; }
        [BindProperty] public string Pay { get; set; } = "now";

        /// <summary>Số ghế mỗi hàng ở bên trái lối đi.</summary>
        public int LeftCols { get { return Trip.SoCot / 2; } }

        public string PricesJson
        {
            get
            {
                Func<int, Dictionary<string, int>> f = delegate (int row)
                {
                    Dictionary<string, int> d = new Dictionary<string, int>();
                    foreach (string l in Schema.LoaiKhach) d[l] = Pricing.Price(Trip.Gia, Trip.LoaiTau, row, l);
                    return d;
                };
                return JsonSerializer.Serialize(new { vip = f(0), std = f(Math.Max(2, Trip.SoHang - 1)) });
            }
        }

        bool Load(string ma)
        {
            DataSet ds = Ferry.LoadTripData();
            Trip = Ferry.BuildTrips(ds, DateTime.Now).FirstOrDefault(t => t.MaChuyen == (ma ?? "").Trim());
            if (Trip == null) return false;
            Ma = Trip.MaChuyen;
            Taken = Ferry.TakenSeats(ds, Trip.MaChuyen);
            return true;
        }

        public IActionResult OnGet(string ma, int? sl)
        {
            if (!Load(ma)) return NotFound();
            Sl = Math.Max(1, Math.Min(AppInfo.MaxSeats, sl ?? 1));
            return Page();
        }

        public IActionResult OnPost()
        {
            if (!Load(Ma)) return NotFound();
            BookRequest rq = new BookRequest { MaChuyen = Ma, HoTen = HoTen, Sdt = Sdt, Email = Email, Cccd = Cccd, PayNow = Pay == "now" };
            foreach (string part in (Ghe ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] kv = part.Split(':');
                rq.Seats.Add(new SeatChoice { Ghe = kv[0], Loai = kv.Length > 1 ? kv[1] : "Người lớn" });
            }
            BookResult r = Ferry.Book(rq);
            if (r.Ok) return Redirect("/Ve?ma=" + string.Join(",", r.MaVe) + "&sdt=" + Uri.EscapeDataString((Sdt ?? "").Trim()) + "&moi=1");
            Error = r.Error;
            Sl = Math.Max(1, rq.Seats.Count);
            return Page();
        }
    }
}
