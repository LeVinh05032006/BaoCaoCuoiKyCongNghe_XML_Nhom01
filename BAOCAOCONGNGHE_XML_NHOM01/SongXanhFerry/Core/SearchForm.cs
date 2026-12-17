using System.Data;
using System.Text.Json;

namespace SongXanhFerry.Core
{
    public class BenOpt { public string Id; public string Name; }

    /// <summary>Dữ liệu cho ô "Tìm chuyến": danh sách bến đi và các bến đến tương ứng với từng bến đi.</summary>
    public class SearchFormVm
    {
        public List<BenOpt> Origins = new List<BenOpt>();
        public Dictionary<string, List<BenOpt>> Dests = new Dictionary<string, List<BenOpt>>();
        public string Di = "", Den = "", Ngay = "";
        public int Sl = 1;

        public string RoutesJson
        {
            get
            {
                return JsonSerializer.Serialize(Dests.ToDictionary(k => k.Key, v => v.Value.Select(b => new { id = b.Id, name = b.Name }).ToList()));
            }
        }

        /// <summary>ds cần có bảng Ben và Tuyen.</summary>
        public static SearchFormVm Create(DataSet ds, string di, string den, string ngay, int sl)
        {
            SearchFormVm vm = new SearchFormVm();
            Dictionary<string, string> ben = ds.Tables["Ben"].AsEnumerable().ToDictionary(r => Val.Str(r["MaBen"]).Trim(), r => Val.Str(r["TenBen"]));
            foreach (DataRow t in ds.Tables["Tuyen"].Rows)
            {
                string a = Val.Str(t["MaBenDi"]).Trim(), b = Val.Str(t["MaBenDen"]).Trim();
                if (!ben.ContainsKey(a) || !ben.ContainsKey(b)) continue;
                if (!vm.Dests.ContainsKey(a)) { vm.Dests[a] = new List<BenOpt>(); vm.Origins.Add(new BenOpt { Id = a, Name = ben[a] }); }
                if (!vm.Dests[a].Any(x => x.Id == b)) vm.Dests[a].Add(new BenOpt { Id = b, Name = ben[b] });
            }
            vm.Di = vm.Dests.ContainsKey(di ?? "") ? di : (vm.Origins.Count > 0 ? vm.Origins[0].Id : "");
            List<BenOpt> ds2 = vm.Dests.ContainsKey(vm.Di) ? vm.Dests[vm.Di] : new List<BenOpt>();
            vm.Den = ds2.Any(x => x.Id == den) ? den : (ds2.Count > 0 ? ds2[0].Id : "");
            DateTime d;
            if (!DateTime.TryParseExact(ngay ?? "", "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out d) || d.Date < DateTime.Today) d = DateTime.Today;
            vm.Ngay = d.ToString("yyyy-MM-dd");
            vm.Sl = Math.Max(1, Math.Min(AppInfo.MaxSeats, sl));
            return vm;
        }
    }
}
