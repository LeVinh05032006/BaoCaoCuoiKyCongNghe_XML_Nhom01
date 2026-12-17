using System.Data;
using System.Xml.Linq;

namespace SongXanhFerry.Core
{
    /// <summary>
    /// Lịch chạy tàu. Tạo thêm chuyến cho các ngày còn thiếu bằng cách lặp lại lịch của 7 ngày gần nhất
    /// (cùng thứ trong tuần), để website luôn có chuyến để bán dù xem vào thời điểm nào.
    /// </summary>
    public static class ScheduleService
    {
        static DateTime lastEnsure = DateTime.MinValue;

        /// <summary>Tự động gia hạn lịch nếu lịch hiện có sắp hết (chạy tối đa mỗi 30 phút).</summary>
        public static void EnsureHorizon(int keepDays = 14, int extendTo = 30)
        {
            if ((DateTime.Now - lastEnsure).TotalMinutes < 30) return;
            lastEnsure = DateTime.Now;
            try
            {
                lock (Repo.XmlLock)
                {
                    XDocument doc = XmlService.LoadData("ChuyenTau.xml");
                    DateTime max = MaxDate(doc);
                    if (max == DateTime.MinValue || max >= DateTime.Today.AddDays(keepDays)) return;
                    Extend(DateTime.Today.AddDays(extendTo), true);
                }
            }
            catch { /* không gia hạn được thì bỏ qua, website vẫn chạy bình thường */ }
        }

        static DateTime MaxDate(XDocument doc)
        {
            DateTime max = DateTime.MinValue;
            foreach (XElement e in doc.Root.Elements("ChuyenTau"))
            {
                DateTime d = Val.ToDateTime(((string)e.Element("NgayKhoiHanh") ?? "").Trim(), DateTime.MinValue);
                if (d > max) max = d;
            }
            return max;
        }

        /// <summary>Tạo chuyến cho các ngày từ (ngày lớn nhất hiện có + 1) đến ngày đích. Trả về số chuyến đã tạo.</summary>
        public static int Extend(DateTime toDate, bool alsoSql)
        {
            lock (Repo.XmlLock)
            {
                XDocument doc = XmlService.LoadData("ChuyenTau.xml");
                DateTime max = MaxDate(doc);
                if (max == DateTime.MinValue || toDate.Date <= max) return 0;
                List<XElement> pattern = doc.Root.Elements("ChuyenTau")
                    .Where(e => Val.ToDateTime(((string)e.Element("NgayKhoiHanh") ?? "").Trim(), DateTime.MinValue) > max.AddDays(-7)).ToList();
                if (pattern.Count == 0) return 0;

                List<string> codes = doc.Root.Elements("ChuyenTau").Select(e => ((string)e.Element("MaChuyen") ?? "").Trim()).ToList();
                DataTable added = Schema.ChuyenTau.NewTable();
                for (DateTime d = max.AddDays(1); d <= toDate.Date; d = d.AddDays(1))
                {
                    foreach (XElement src in pattern.Where(e => Val.ToDateTime(((string)e.Element("NgayKhoiHanh") ?? "").Trim(), DateTime.MinValue).DayOfWeek == d.DayOfWeek))
                    {
                        string ma = Schema.ChuyenTau.NextCode(codes);
                        codes.Add(ma);
                        string[] v = { ma, S(src, "MaTuyen"), S(src, "MaTau"), d.ToString("yyyy-MM-dd"), S(src, "GioKhoiHanh"), S(src, "GiaVe"), "Mở bán" };
                        doc.Root.Add(new XElement("ChuyenTau",
                            new XElement("MaChuyen", v[0]), new XElement("MaTuyen", v[1]), new XElement("MaTau", v[2]),
                            new XElement("NgayKhoiHanh", v[3]), new XElement("GioKhoiHanh", v[4]),
                            new XElement("GiaVe", v[5]), new XElement("TrangThai", v[6])));
                        DataRow r = added.NewRow();
                        r["MaChuyen"] = v[0]; r["MaTuyen"] = v[1]; r["MaTau"] = v[2]; r["NgayKhoiHanh"] = v[3];
                        r["GioKhoiHanh"] = v[4]; r["GiaVe"] = Val.Int(v[5]); r["TrangThai"] = v[6];
                        added.Rows.Add(r);
                    }
                }
                XmlService.Save(doc, AppConfig.DataFile("ChuyenTau.xml"));
                if (alsoSql && added.Rows.Count > 0 && Repo.UseSql)
                {
                    try { DataSync.UpsertToSqlServer(Schema.ChuyenTau, added, false); }
                    catch (Exception ex) { Repo.MarkSqlFailed(ex); }
                }
                return added.Rows.Count;
            }
        }

        static string S(XElement e, string n) { return ((string)e.Element(n) ?? "").Trim(); }
    }
}
