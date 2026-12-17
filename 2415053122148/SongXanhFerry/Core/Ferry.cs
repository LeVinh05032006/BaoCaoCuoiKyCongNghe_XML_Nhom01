using System.Data;
using System.Data.Common;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace SongXanhFerry.Core
{
    /// <summary>Một chuyến tàu đã ghép đủ thông tin tuyến, bến, tàu và số ghế còn lại.</summary>
    public class TripInfo
    {
        public string MaChuyen, MaTuyen, TenTuyen, MaBenDi, MaBenDen, TenBenDi, TenBenDen;
        public string MaTau, TenTau, LoaiTau, Gio, TrangThai;
        public DateTime Ngay, Depart, Arrive;
        public int Gia, ThoiGian, KhoangCach, SoHang, SoCot, Capacity, Sold;
        public string Status;       // Mở bán | Hết chỗ | Đã đóng bán | Tạm dừng
        public int Free { get { return Math.Max(0, Capacity - Sold); } }
        public bool CanBook { get { return Status == "Mở bán"; } }
    }

    public class TicketView
    {
        public string MaVe, MaKH, TenKH, Sdt, SoGhe, LoaiKhach, TrangThai;
        public int GiaBan;
        public string NgayDat;
        public TripInfo Trip;
        public bool CanCancel;
    }

    public class SeatChoice { public string Ghe; public string Loai; }

    public class BookRequest
    {
        public string MaChuyen, HoTen, Sdt, Email, Cccd;
        public bool PayNow;
        public List<SeatChoice> Seats = new List<SeatChoice>();
    }

    public class BookResult
    {
        public bool Ok;
        public string Error = "";
        public string MaKH = "";
        public int Tong;
        public List<string> MaVe = new List<string>();
        public static BookResult Fail(string msg) { return new BookResult { Ok = false, Error = msg }; }
    }

    /// <summary>Quy tắc tính giá vé: hạng ghế (VIP) và loại khách. Tính bằng số nguyên để không sai số.</summary>
    public static class Pricing
    {
        public static int TypePct(string loai)
        {
            switch (loai) { case "Trẻ em": return 50; case "Người cao tuổi": return 80; default: return 100; }
        }

        /// <summary>Hai hàng ghế đầu của tàu cao tốc là ghế VIP (giá cao hơn 20%).</summary>
        public static bool IsVip(string loaiTau, int rowIndex) { return loaiTau == "Tàu cao tốc" && rowIndex < 2; }

        public static int Price(int basePrice, string loaiTau, int rowIndex, string loaiKhach)
        {
            int pct = (IsVip(loaiTau, rowIndex) ? 120 : 100) * TypePct(loaiKhach) / 100;
            return Val.RoundThousand(basePrice * pct / 100);
        }
    }

    public static class Seats
    {
        public static string Code(int row, int col) { return ((char)('A' + row)).ToString() + (col + 1); }

        public static bool TryParse(string code, int soHang, int soCot, out int row, out int col)
        {
            row = col = -1;
            if (string.IsNullOrEmpty(code) || code.Length < 2) return false;
            char r = code[0];
            int c;
            if (r < 'A' || r > 'Z' || !int.TryParse(code.Substring(1), out c)) return false;
            row = r - 'A'; col = c - 1;
            return row >= 0 && row < soHang && col >= 0 && col < soCot && Code(row, col) == code;
        }
    }

    /// <summary>Nghiệp vụ chính của hệ thống: tìm chuyến, xem ghế, đặt vé, hủy vé, tra cứu vé.</summary>
    public static class Ferry
    {
        static readonly Regex Phone = new Regex(@"^0\d{9}$");
        static readonly Regex Cccd = new Regex(@"^(\d{9}|\d{12})$");
        static readonly Regex Mail = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");

        static string S(XElement e, string n) { return ((string)e.Element(n) ?? "").Trim(); }

        // ------------------------------------------------------------ đọc dữ liệu
        public static DataSet LoadTripData()
        {
            return Repo.Snapshot(Schema.Ben, Schema.Tau, Schema.Tuyen, Schema.ChuyenTau, Schema.Ve);
        }

        /// <summary>Ghép các bảng thành danh sách chuyến đầy đủ thông tin (cần các bảng Ben, Tau, Tuyen, ChuyenTau, Ve).</summary>
        public static List<TripInfo> BuildTrips(DataSet ds, DateTime now)
        {
            Dictionary<string, DataRow> ben = ds.Tables["Ben"].AsEnumerable().ToDictionary(r => Val.Str(r["MaBen"]).Trim(), r => r);
            Dictionary<string, DataRow> tau = ds.Tables["Tau"].AsEnumerable().ToDictionary(r => Val.Str(r["MaTau"]).Trim(), r => r);
            Dictionary<string, DataRow> tuyen = ds.Tables["Tuyen"].AsEnumerable().ToDictionary(r => Val.Str(r["MaTuyen"]).Trim(), r => r);
            Dictionary<string, int> sold = ds.Tables["Ve"].AsEnumerable()
                .Where(v => Val.Str(v["TrangThai"]) != Schema.Cancelled)
                .GroupBy(v => Val.Str(v["MaChuyen"]).Trim()).ToDictionary(g => g.Key, g => g.Count());

            List<TripInfo> list = new List<TripInfo>();
            foreach (DataRow c in ds.Tables["ChuyenTau"].Rows)
            {
                DataRow tu, ta;
                if (!tuyen.TryGetValue(Val.Str(c["MaTuyen"]).Trim(), out tu) || !tau.TryGetValue(Val.Str(c["MaTau"]).Trim(), out ta)) continue;
                DataRow bd, bn;
                ben.TryGetValue(Val.Str(tu["MaBenDi"]).Trim(), out bd);
                ben.TryGetValue(Val.Str(tu["MaBenDen"]).Trim(), out bn);
                DateTime depart;
                if (!Val.TryDateTime(Val.Str(c["NgayKhoiHanh"]), Val.Str(c["GioKhoiHanh"]), out depart)) continue;

                TripInfo t = new TripInfo();
                t.MaChuyen = Val.Str(c["MaChuyen"]).Trim();
                t.MaTuyen = Val.Str(tu["MaTuyen"]).Trim(); t.TenTuyen = Val.Str(tu["TenTuyen"]);
                t.MaBenDi = Val.Str(tu["MaBenDi"]).Trim(); t.MaBenDen = Val.Str(tu["MaBenDen"]).Trim();
                t.TenBenDi = bd == null ? t.MaBenDi : Val.Str(bd["TenBen"]);
                t.TenBenDen = bn == null ? t.MaBenDen : Val.Str(bn["TenBen"]);
                t.MaTau = Val.Str(ta["MaTau"]).Trim(); t.TenTau = Val.Str(ta["TenTau"]); t.LoaiTau = Val.Str(ta["LoaiTau"]);
                t.SoHang = Val.Int(ta["SoHang"]); t.SoCot = Val.Int(ta["SoCot"]);
                t.Capacity = t.SoHang * t.SoCot;
                t.ThoiGian = Val.Int(tu["ThoiGian"]); t.KhoangCach = Val.Int(tu["KhoangCach"]);
                t.Gia = Val.Int(c["GiaVe"]);
                t.TrangThai = Val.Str(c["TrangThai"]);
                t.Gio = Val.Str(c["GioKhoiHanh"]);
                t.Depart = depart; t.Ngay = depart.Date; t.Arrive = depart.AddMinutes(t.ThoiGian);
                int n; sold.TryGetValue(t.MaChuyen, out n); t.Sold = n;

                if (t.TrangThai != "Mở bán" || Val.Str(ta["TrangThai"]) != "Hoạt động") t.Status = "Tạm dừng";
                else if (t.Depart.AddMinutes(-AppInfo.CloseMinutes) <= now) t.Status = "Đã đóng bán";
                else if (t.Free == 0) t.Status = "Hết chỗ";
                else t.Status = "Mở bán";
                list.Add(t);
            }
            return list;
        }

        public static TripInfo FindTrip(string maChuyen)
        {
            if (string.IsNullOrWhiteSpace(maChuyen)) return null;
            return BuildTrips(LoadTripData(), DateTime.Now).FirstOrDefault(t => t.MaChuyen == maChuyen.Trim());
        }

        public static List<TripInfo> Search(List<TripInfo> all, string benDi, string benDen, DateTime ngay)
        {
            return all.Where(t => t.MaBenDi == benDi && t.MaBenDen == benDen && t.Ngay == ngay.Date).OrderBy(t => t.Depart).ToList();
        }

        /// <summary>Các ngày (từ ngày from trở đi) còn chuyến chạy trên tuyến benDi → benDen.</summary>
        public static List<DateTime> UpcomingDates(List<TripInfo> all, string benDi, string benDen, DateTime from, int count)
        {
            return all.Where(t => t.MaBenDi == benDi && t.MaBenDen == benDen && t.Ngay >= from.Date && t.Status != "Tạm dừng")
                      .Select(t => t.Ngay).Distinct().OrderBy(d => d).Take(count).ToList();
        }

        public static HashSet<string> TakenSeats(DataSet ds, string maChuyen)
        {
            return new HashSet<string>(ds.Tables["Ve"].AsEnumerable()
                .Where(v => Val.Str(v["MaChuyen"]).Trim() == maChuyen && Val.Str(v["TrangThai"]) != Schema.Cancelled)
                .Select(v => Val.Str(v["SoGhe"]).Trim()));
        }

        // ------------------------------------------------------------ tra cứu vé
        /// <summary>Lấy các vé của khách có số điện thoại sdt; có thể lọc theo danh sách mã vé.</summary>
        public static List<TicketView> FindTickets(string sdt, IEnumerable<string> codes)
        {
            sdt = (sdt ?? "").Trim();
            if (!Phone.IsMatch(sdt)) return new List<TicketView>();
            DataSet ds = Repo.Snapshot(Schema.Ben, Schema.Tau, Schema.Tuyen, Schema.KhachHang, Schema.ChuyenTau, Schema.Ve);
            DateTime now = DateTime.Now;
            Dictionary<string, TripInfo> trips = BuildTrips(ds, now).ToDictionary(t => t.MaChuyen, t => t);
            Dictionary<string, DataRow> kh = ds.Tables["KhachHang"].AsEnumerable()
                .Where(r => Val.Str(r["SoDienThoai"]).Trim() == sdt).ToDictionary(r => Val.Str(r["MaKH"]).Trim(), r => r);
            HashSet<string> filter = codes == null ? null : new HashSet<string>(codes.Select(c => (c ?? "").Trim().ToUpperInvariant()).Where(c => c.Length > 0));

            List<TicketView> list = new List<TicketView>();
            foreach (DataRow v in ds.Tables["Ve"].Rows)
            {
                string maKH = Val.Str(v["MaKH"]).Trim();
                DataRow k;
                if (!kh.TryGetValue(maKH, out k)) continue;
                string maVe = Val.Str(v["MaVe"]).Trim();
                if (filter != null && filter.Count > 0 && !filter.Contains(maVe.ToUpperInvariant())) continue;
                TripInfo t;
                if (!trips.TryGetValue(Val.Str(v["MaChuyen"]).Trim(), out t)) continue;
                TicketView tv = new TicketView
                {
                    MaVe = maVe, MaKH = maKH, TenKH = Val.Str(k["HoTen"]), Sdt = sdt,
                    SoGhe = Val.Str(v["SoGhe"]), LoaiKhach = Val.Str(v["LoaiKhach"]), GiaBan = Val.Int(v["GiaBan"]),
                    NgayDat = Val.Str(v["NgayDat"]), TrangThai = Val.Str(v["TrangThai"]), Trip = t
                };
                tv.CanCancel = tv.TrangThai != Schema.Cancelled && t.Depart.AddMinutes(-AppInfo.CancelMinutes) > now;
                list.Add(tv);
            }
            return list.OrderByDescending(x => x.Trip.Depart).ThenBy(x => x.MaVe).ToList();
        }

        // ------------------------------------------------------------ đặt vé
        class Plan
        {
            public TripInfo Trip;
            public string Name, Sdt, Email, Cccd, Status;
            public List<SeatChoice> Seats = new List<SeatChoice>();
            public List<int> Prices = new List<int>();
        }

        public static BookResult Book(BookRequest rq)
        {
            if (rq == null) return BookResult.Fail("Yêu cầu không hợp lệ.");
            Plan p = new Plan();
            p.Name = Regex.Replace((rq.HoTen ?? "").Trim(), @"\s+", " ");
            p.Sdt = (rq.Sdt ?? "").Trim();
            p.Email = (rq.Email ?? "").Trim();
            p.Cccd = (rq.Cccd ?? "").Trim();
            p.Status = rq.PayNow ? Schema.Paid : Schema.Booked;

            if (p.Name.Length == 0 || p.Name.Length > 100) return BookResult.Fail("Vui lòng nhập họ tên người đặt vé (tối đa 100 ký tự).");
            if (!Phone.IsMatch(p.Sdt)) return BookResult.Fail("Số điện thoại phải gồm 10 chữ số, bắt đầu bằng 0.");
            if (p.Email.Length > 0 && (p.Email.Length > 100 || !Mail.IsMatch(p.Email))) return BookResult.Fail("Email không đúng định dạng.");
            if (p.Cccd.Length > 0 && !Cccd.IsMatch(p.Cccd)) return BookResult.Fail("CCCD phải gồm 9 hoặc 12 chữ số.");
            if (rq.Seats == null || rq.Seats.Count == 0) return BookResult.Fail("Bạn chưa chọn ghế nào.");
            if (rq.Seats.Count > AppInfo.MaxSeats) return BookResult.Fail("Mỗi lần chỉ đặt tối đa " + AppInfo.MaxSeats + " ghế.");

            p.Trip = FindTrip(rq.MaChuyen);
            if (p.Trip == null) return BookResult.Fail("Không tìm thấy chuyến tàu.");
            if (p.Trip.Status == "Tạm dừng") return BookResult.Fail("Chuyến tàu này đang tạm dừng khai thác (thời tiết hoặc bảo dưỡng tàu).");
            if (p.Trip.Status == "Đã đóng bán") return BookResult.Fail("Chuyến tàu đã đóng bán vé (đóng bán trước giờ khởi hành " + AppInfo.CloseMinutes + " phút).");

            HashSet<string> seen = new HashSet<string>();
            foreach (SeatChoice s in rq.Seats)
            {
                string ghe = (s.Ghe ?? "").Trim().ToUpperInvariant();
                string loai = Schema.LoaiKhach.Contains(s.Loai ?? "") ? s.Loai : "Người lớn";
                int row, col;
                if (!Seats.TryParse(ghe, p.Trip.SoHang, p.Trip.SoCot, out row, out col)) return BookResult.Fail("Ghế " + ghe + " không tồn tại trên tàu này.");
                if (!seen.Add(ghe)) return BookResult.Fail("Ghế " + ghe + " bị chọn hai lần.");
                p.Seats.Add(new SeatChoice { Ghe = ghe, Loai = loai });
                p.Prices.Add(Pricing.Price(p.Trip.Gia, p.Trip.LoaiTau, row, loai));
            }

            try
            {
                return Repo.UseSql ? PersistSql(p) : PersistXml(p);
            }
            catch (Exception ex)
            {
                if (Repo.UseSql) Repo.MarkSqlFailed(ex);
                return BookResult.Fail("Không lưu được vé, vui lòng thử lại. (" + ex.Message + ")");
            }
        }

        static BookResult SeatTaken(string ghe)
        {
            return BookResult.Fail("Ghế " + ghe + " vừa có người khác đặt. Vui lòng chọn ghế khác.");
        }

        static BookResult PersistSql(Plan p)
        {
            string today = DateTime.Today.ToString("yyyy-MM-dd");
            using (DbConnection c = Db.Sql())
            using (DbTransaction tx = c.BeginTransaction())
            {
                // khóa dòng chuyến: các lần đặt vé cùng chuyến sẽ xếp hàng, không thể đặt trùng ghế
                object st = Db.Scalar(c, tx, "SELECT TrangThai FROM dbo.ChuyenTau WITH (UPDLOCK, ROWLOCK) WHERE MaChuyen=@c", ("@c", p.Trip.MaChuyen));
                if (st == null || st == DBNull.Value) { tx.Rollback(); return BookResult.Fail("Không tìm thấy chuyến tàu."); }
                if (Val.Str(st) != "Mở bán") { tx.Rollback(); return BookResult.Fail("Chuyến tàu này đang tạm dừng khai thác."); }

                DataTable taken = Db.TableTx(c, tx, "SELECT SoGhe FROM dbo.Ve WITH (UPDLOCK, HOLDLOCK) WHERE MaChuyen=@c AND TrangThai<>@h",
                    ("@c", p.Trip.MaChuyen), ("@h", Schema.Cancelled));
                HashSet<string> set = new HashSet<string>(taken.AsEnumerable().Select(r => Val.Str(r["SoGhe"]).Trim()));
                foreach (SeatChoice s in p.Seats) if (set.Contains(s.Ghe)) { tx.Rollback(); return SeatTaken(s.Ghe); }

                object kh = Db.Scalar(c, tx, "SELECT TOP 1 MaKH FROM dbo.KhachHang WITH (UPDLOCK, HOLDLOCK) WHERE SoDienThoai=@p ORDER BY MaKH", ("@p", p.Sdt));
                string maKH;
                if (kh == null || kh == DBNull.Value)
                {
                    int max = Val.Int(Db.Scalar(c, tx, "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(MaKH,3,10) AS INT)),0) FROM dbo.KhachHang WITH (UPDLOCK, HOLDLOCK) WHERE MaKH LIKE 'KH[0-9]%'"));
                    maKH = "KH" + (max + 1).ToString().PadLeft(3, '0');
                    Db.Exec(c, tx, "INSERT INTO dbo.KhachHang(MaKH,HoTen,GioiTinh,NgaySinh,SoDienThoai,Email,CCCD,DiemTichLuy) VALUES(@k,@n,NULL,NULL,@p,@e,@i,0)",
                        ("@k", maKH), ("@n", p.Name), ("@p", p.Sdt),
                        ("@e", p.Email.Length == 0 ? null : p.Email), ("@i", p.Cccd.Length == 0 ? null : p.Cccd));
                }
                else maKH = Val.Str(kh).Trim();

                int maxVe = Val.Int(Db.Scalar(c, tx, "SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(MaVe,3,10) AS INT)),0) FROM dbo.Ve WITH (UPDLOCK, HOLDLOCK) WHERE MaVe LIKE 'VE[0-9]%'"));
                BookResult res = new BookResult { Ok = true, MaKH = maKH };
                for (int i = 0; i < p.Seats.Count; i++)
                {
                    string maVe = "VE" + (maxVe + 1 + i).ToString().PadLeft(4, '0');
                    Db.Exec(c, tx, "INSERT INTO dbo.Ve(MaVe,MaChuyen,MaKH,SoGhe,LoaiKhach,GiaBan,NgayDat,TrangThai) VALUES(@v,@c,@k,@g,@l,@b,CONVERT(date,@d,23),@t)",
                        ("@v", maVe), ("@c", p.Trip.MaChuyen), ("@k", maKH), ("@g", p.Seats[i].Ghe), ("@l", p.Seats[i].Loai),
                        ("@b", p.Prices[i]), ("@d", today), ("@t", p.Status));
                    res.MaVe.Add(maVe); res.Tong += p.Prices[i];
                }
                tx.Commit();
                return res;
            }
        }

        static BookResult PersistXml(Plan p)
        {
            string today = DateTime.Today.ToString("yyyy-MM-dd");
            lock (Repo.XmlLock)
            {
                XDocument ct = XmlService.LoadData("ChuyenTau.xml");
                XDocument ve = XmlService.LoadData("Ve.xml");
                XDocument kh = XmlService.LoadData("KhachHang.xml");

                XElement trip = ct.Root.Elements("ChuyenTau").FirstOrDefault(x => S(x, "MaChuyen") == p.Trip.MaChuyen);
                if (trip == null) return BookResult.Fail("Không tìm thấy chuyến tàu.");
                if (S(trip, "TrangThai") != "Mở bán") return BookResult.Fail("Chuyến tàu này đang tạm dừng khai thác.");

                HashSet<string> taken = new HashSet<string>(ve.Root.Elements("Ve")
                    .Where(x => S(x, "MaChuyen") == p.Trip.MaChuyen && S(x, "TrangThai") != Schema.Cancelled).Select(x => S(x, "SoGhe")));
                foreach (SeatChoice s in p.Seats) if (taken.Contains(s.Ghe)) return SeatTaken(s.Ghe);

                XElement k = kh.Root.Elements("KhachHang").FirstOrDefault(x => S(x, "SoDienThoai") == p.Sdt);
                string maKH;
                bool newCustomer = k == null;
                if (newCustomer)
                {
                    maKH = Schema.KhachHang.NextCode(kh.Root.Elements("KhachHang").Select(x => S(x, "MaKH")));
                    kh.Root.Add(new XElement("KhachHang",
                        new XElement("MaKH", maKH), new XElement("HoTen", p.Name), new XElement("GioiTinh", ""),
                        new XElement("NgaySinh", ""), new XElement("SoDienThoai", p.Sdt), new XElement("Email", p.Email),
                        new XElement("CCCD", p.Cccd), new XElement("DiemTichLuy", 0)));
                }
                else maKH = S(k, "MaKH");

                List<string> codes = ve.Root.Elements("Ve").Select(x => S(x, "MaVe")).ToList();
                BookResult res = new BookResult { Ok = true, MaKH = maKH };
                for (int i = 0; i < p.Seats.Count; i++)
                {
                    string maVe = Schema.Ve.NextCode(codes);
                    codes.Add(maVe);
                    ve.Root.Add(new XElement("Ve",
                        new XElement("MaVe", maVe), new XElement("MaChuyen", p.Trip.MaChuyen), new XElement("MaKH", maKH),
                        new XElement("SoGhe", p.Seats[i].Ghe), new XElement("LoaiKhach", p.Seats[i].Loai),
                        new XElement("GiaBan", p.Prices[i]), new XElement("NgayDat", today), new XElement("TrangThai", p.Status)));
                    res.MaVe.Add(maVe); res.Tong += p.Prices[i];
                }
                if (newCustomer) XmlService.Save(kh, AppConfig.DataFile("KhachHang.xml"));
                XmlService.Save(ve, AppConfig.DataFile("Ve.xml"));
                return res;
            }
        }

        // ------------------------------------------------------------ hủy vé
        /// <summary>Hủy một vé của khách (phải đúng số điện thoại và còn ít nhất 2 giờ trước giờ khởi hành). Trả về chuỗi rỗng nếu thành công.</summary>
        public static string Cancel(string maVe, string sdt)
        {
            maVe = (maVe ?? "").Trim();
            TicketView tv = FindTickets(sdt, new[] { maVe }).FirstOrDefault(t => t.MaVe == maVe);
            if (tv == null) return "Không tìm thấy vé " + maVe + " ứng với số điện thoại này.";
            if (tv.TrangThai == Schema.Cancelled) return "Vé " + maVe + " đã được hủy trước đó.";
            if (!tv.CanCancel) return "Chỉ được hủy vé trước giờ khởi hành ít nhất " + (AppInfo.CancelMinutes / 60) + " giờ.";
            try
            {
                if (Repo.UseSql)
                {
                    int n = Db.SqlExec("UPDATE dbo.Ve SET TrangThai=@h WHERE MaVe=@v AND TrangThai<>@h", ("@h", Schema.Cancelled), ("@v", maVe));
                    return n == 1 ? "" : "Không hủy được vé " + maVe + ".";
                }
                lock (Repo.XmlLock)
                {
                    XDocument ve = XmlService.LoadData("Ve.xml");
                    XElement e = ve.Root.Elements("Ve").FirstOrDefault(x => S(x, "MaVe") == maVe);
                    if (e == null) return "Không tìm thấy vé " + maVe + ".";
                    e.Element("TrangThai").Value = Schema.Cancelled;
                    XmlService.Save(ve, AppConfig.DataFile("Ve.xml"));
                    return "";
                }
            }
            catch (Exception ex)
            {
                if (Repo.UseSql) Repo.MarkSqlFailed(ex);
                return "Không hủy được vé: " + ex.Message;
            }
        }
    }
}
