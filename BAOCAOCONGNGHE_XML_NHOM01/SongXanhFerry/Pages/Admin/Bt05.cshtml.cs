using System.Data;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages.Admin
{
    /// <summary>Bài tập 5: quản lý chuyến tàu bằng XDocument (LINQ to XML).</summary>
    public class Bt05Model : AdminPage
    {
        static readonly TableDef D = Schema.ChuyenTau;
        const string File_ = "ChuyenTau.xml";
        public class Row { public string Ma, MaTuyen, TenTuyen, MaTau, TenTau, Ngay, Gio, TrangThai; public int Gia, Ve; }
        public List<Row> Rows = new List<Row>();
        public Dictionary<string, string> Form = new Dictionary<string, string>();
        public List<(string Ma, string Ten, int Phut, int Km)> Tuyens = new List<(string, string, int, int)>();
        public List<(string Ma, string Ten, string Loai)> Taus = new List<(string, string, string)>();
        public string Ngay = "", MaTuyen = "", NextCode = "", LastDate = "";
        public bool Editing;
        public int Total;

        static string S(XElement e, string n) { return ((string)e.Element(n) ?? "").Trim(); }

        void Load(string ngay, string tuyen, string edit)
        {
            Ngay = (ngay ?? "").Trim(); MaTuyen = (tuyen ?? "").Trim();
            XDocument doc = XmlService.LoadData(File_), t = XmlService.LoadData("Tuyen.xml"), a = XmlService.LoadData("Tau.xml"), v = XmlService.LoadData("Ve.xml");
            Tuyens = t.Root.Elements("Tuyen").Select(x => (S(x, "MaTuyen"), S(x, "TenTuyen"), Val.Int(S(x, "ThoiGian")), Val.Int(S(x, "KhoangCach")))).ToList();
            Taus = a.Root.Elements("Tau").Where(x => S(x, "TrangThai") == "Hoạt động").Select(x => (S(x, "MaTau"), S(x, "TenTau"), S(x, "LoaiTau"))).ToList();
            var tenT = Tuyens.ToDictionary(x => x.Ma, x => x.Ten);
            var tenA = a.Root.Elements("Tau").ToDictionary(x => S(x, "MaTau"), x => S(x, "TenTau"));
            var sold = v.Root.Elements("Ve").Where(x => S(x, "TrangThai") != Schema.Cancelled).GroupBy(x => S(x, "MaChuyen")).ToDictionary(g => g.Key, g => g.Count());
            Total = doc.Root.Elements("ChuyenTau").Count();
            LastDate = doc.Root.Elements("ChuyenTau").Select(x => S(x, "NgayKhoiHanh")).DefaultIfEmpty("").Max();
            NextCode = D.NextCode(doc.Root.Elements("ChuyenTau").Select(x => S(x, "MaChuyen")));

            var q = from c in doc.Root.Elements("ChuyenTau")
                    where Ngay.Length == 0 || S(c, "NgayKhoiHanh") == Ngay
                    where MaTuyen.Length == 0 || S(c, "MaTuyen") == MaTuyen
                    orderby S(c, "NgayKhoiHanh"), S(c, "GioKhoiHanh"), S(c, "MaChuyen")
                    select c;
            foreach (XElement c in q.Take(300))
            {
                string ma = S(c, "MaChuyen");
                Rows.Add(new Row
                {
                    Ma = ma, MaTuyen = S(c, "MaTuyen"), TenTuyen = tenT.ContainsKey(S(c, "MaTuyen")) ? tenT[S(c, "MaTuyen")] : "(không rõ)",
                    MaTau = S(c, "MaTau"), TenTau = tenA.ContainsKey(S(c, "MaTau")) ? tenA[S(c, "MaTau")] : "(không rõ)",
                    Ngay = S(c, "NgayKhoiHanh"), Gio = S(c, "GioKhoiHanh"), Gia = Val.Int(S(c, "GiaVe")), TrangThai = S(c, "TrangThai"),
                    Ve = sold.ContainsKey(ma) ? sold[ma] : 0
                });
            }
            foreach (Col c in D.Cols) Form[c.Name] = "";
            Form["NgayKhoiHanh"] = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd");
            Form["TrangThai"] = "Mở bán";
            if (!string.IsNullOrEmpty(edit))
            {
                XElement c = doc.Root.Elements("ChuyenTau").FirstOrDefault(x => S(x, "MaChuyen") == edit);
                if (c != null) { Editing = true; foreach (Col col in D.Cols) Form[col.Name] = S(c, col.Name); }
            }
        }

        public void OnGet(string ngay, string tuyen, string edit, string all)
        {
            Flash();
            try { Load(all == "1" ? "" : (ngay ?? DateTime.Today.ToString("yyyy-MM-dd")), tuyen, edit); }
            catch (Exception ex) { Err = "Không đọc được ChuyenTau.xml: " + ex.Message; }
        }

        public IActionResult OnPostSave()
        {
            try
            {
                bool isNew = F("mode") == "new";
                lock (Repo.XmlLock)
                {
                    XDocument doc = XmlService.LoadData(File_);
                    string ma = F("MaChuyen");
                    if (isNew && ma.Length == 0) ma = D.NextCode(doc.Root.Elements("ChuyenTau").Select(x => S(x, "MaChuyen")));
                    Func<string, string> get = c => c == "MaChuyen" ? ma : F(c);
                    string err = Validator.Check(D, get);
                    if (err.Length > 0) return Back(null, err, isNew ? null : new { edit = ma });

                    XElement cur = doc.Root.Elements("ChuyenTau").FirstOrDefault(x => S(x, "MaChuyen") == ma);
                    if (isNew && cur != null) return Back(null, "Mã chuyến " + ma + " đã tồn tại.");
                    if (!isNew && cur == null) return Back(null, "Không tìm thấy chuyến " + ma + ".");

                    XElement tuyen = XmlService.LoadData("Tuyen.xml").Root.Elements("Tuyen").FirstOrDefault(x => S(x, "MaTuyen") == get("MaTuyen"));
                    if (tuyen == null) return Back(null, "Tuyến " + get("MaTuyen") + " không tồn tại.");
                    XElement tau = XmlService.LoadData("Tau.xml").Root.Elements("Tau").FirstOrDefault(x => S(x, "MaTau") == get("MaTau"));
                    if (tau == null) return Back(null, "Tàu " + get("MaTau") + " không tồn tại.");
                    if (S(tau, "TrangThai") != "Hoạt động") return Back(null, "Tàu " + S(tau, "TenTau") + " đang bảo dưỡng, không thể xếp chuyến.");

                    DateTime dep;
                    if (!Val.TryDateTime(get("NgayKhoiHanh"), get("GioKhoiHanh"), out dep)) return Back(null, "Ngày hoặc giờ khởi hành không hợp lệ.");
                    if (isNew && dep.Date < DateTime.Today) return Back(null, "Không thể tạo chuyến cho ngày đã qua.");
                    int phut = Val.Int(S(tuyen, "ThoiGian"));

                    // Một tàu không thể chạy hai chuyến trùng thời gian (cộng 15 phút quay đầu)
                    foreach (XElement o in doc.Root.Elements("ChuyenTau"))
                    {
                        if (S(o, "MaChuyen") == ma || S(o, "MaTau") != get("MaTau") || S(o, "NgayKhoiHanh") != get("NgayKhoiHanh")) continue;
                        DateTime od;
                        if (!Val.TryDateTime(S(o, "NgayKhoiHanh"), S(o, "GioKhoiHanh"), out od)) continue;
                        XElement ot = XmlService.LoadData("Tuyen.xml").Root.Elements("Tuyen").FirstOrDefault(x => S(x, "MaTuyen") == S(o, "MaTuyen"));
                        int op = ot == null ? 60 : Val.Int(S(ot, "ThoiGian"));
                        if (dep < od.AddMinutes(op + 15) && od < dep.AddMinutes(phut + 15))
                            return Back(null, "Tàu " + S(tau, "TenTau") + " đã có chuyến " + S(o, "MaChuyen") + " lúc " + S(o, "GioKhoiHanh") + " trùng thời gian.");
                    }

                    int sold = XmlService.LoadData("Ve.xml").Root.Elements("Ve").Count(x => S(x, "MaChuyen") == ma && S(x, "TrangThai") != Schema.Cancelled);
                    if (!isNew && sold > 0)
                    {
                        foreach (string c in new[] { "MaTuyen", "MaTau", "NgayKhoiHanh", "GioKhoiHanh", "GiaVe" })
                            if (c == "GiaVe" ? Val.Int(S(cur, c)) != Val.Int(get(c)) : S(cur, c) != get(c))
                                return Back(null, "Chuyến " + ma + " đã có " + sold + " vé. Chỉ được đổi trạng thái (Mở bán/Tạm dừng), không đổi tuyến, tàu, thời gian hay giá vé.", new { edit = ma });
                    }
                    if (isNew) { cur = new XElement("ChuyenTau"); foreach (Col c in D.Cols) cur.Add(new XElement(c.Name)); doc.Root.Add(cur); }
                    foreach (Col c in D.Cols) cur.SetElementValue(c.Name, c.Kind == Kind.Int ? Val.Int(get(c.Name)).ToString() : get(c.Name));
                    XmlService.Save(doc, AppConfig.DataFile(File_));

                    DataTable one = D.NewTable(); DataRow r = one.NewRow();
                    foreach (Col c in D.Cols) r[c.Name] = c.Kind == Kind.Int ? (object)Val.Int(get(c.Name)) : get(c.Name);
                    one.Rows.Add(r);
                    return Back((isNew ? "Đã thêm chuyến " : "Đã cập nhật chuyến ") + ma + "." + Push(D, one), null, new { ngay = get("NgayKhoiHanh") });
                }
            }
            catch (Exception ex) { return Back(null, "Lỗi: " + ex.Message); }
        }

        public IActionResult OnPostDelete(string ma, string ngay)
        {
            try
            {
                ma = (ma ?? "").Trim();
                lock (Repo.XmlLock)
                {
                    XDocument doc = XmlService.LoadData(File_);
                    XElement cur = doc.Root.Elements("ChuyenTau").FirstOrDefault(x => S(x, "MaChuyen") == ma);
                    if (cur == null) return Back(null, "Không tìm thấy chuyến " + ma + ".");
                    int ve = XmlService.LoadData("Ve.xml").Root.Elements("Ve").Count(x => S(x, "MaChuyen") == ma);
                    if (ve > 0) return Back(null, "Không thể xóa chuyến " + ma + ": đã có " + ve + " vé. Hãy chuyển trạng thái sang Tạm dừng.", new { ngay });
                    cur.Remove();
                    XmlService.Save(doc, AppConfig.DataFile(File_));
                }
                return Back("Đã xóa chuyến " + ma + "." + DeleteSql(D, ma), null, new { ngay });
            }
            catch (Exception ex) { return Back(null, "Lỗi: " + ex.Message); }
        }

        public IActionResult OnPostSinhLich()
        {
            try
            {
                DateTime to;
                if (!DateTime.TryParseExact(F("den"), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out to))
                    return Back(null, "Ngày kết thúc không hợp lệ.");
                if (to > DateTime.Today.AddDays(120)) return Back(null, "Chỉ được sinh lịch tối đa 120 ngày kể từ hôm nay.");
                int n = ScheduleService.Extend(to, true);
                return Back(n > 0 ? "Đã sinh thêm " + n + " chuyến (lặp lại lịch 7 ngày gần nhất)." : "Lịch đã có đến ngày này rồi, không cần sinh thêm.");
            }
            catch (Exception ex) { return Back(null, "Lỗi: " + ex.Message); }
        }

        public IActionResult OnPostSync()
        {
            try
            {
                SyncResult r;
                lock (Repo.XmlLock) r = DataSync.UpsertToSqlServer(D, XmlService.LoadTable(D), true);
                Repo.Reset();
                return r.Failed == 0 ? Back("Đã đồng bộ bảng ChuyenTau lên SQL Server. " + r.Summary) : Back(null, r.Summary + " — " + string.Join("; ", r.Errors.Take(5)));
            }
            catch (Exception ex) { return Back(null, "Không đồng bộ được: " + ex.Message + " (hãy tạo CSDL ở BT12 Câu 1 trước)."); }
        }
    }
}
