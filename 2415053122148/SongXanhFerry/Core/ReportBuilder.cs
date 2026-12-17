using System.Data;
using System.Xml.Linq;

namespace SongXanhFerry.Core
{
    /// <summary>Bài tập 12 - Câu 2: dùng LINQ to XML dựng báo cáo doanh thu theo tuyến từ các bảng của CSDL.</summary>
    public static class ReportBuilder
    {
        /// <summary>ds phải có các bảng Tuyen, Tau, ChuyenTau, Ve.</summary>
        public static XDocument Build(DataSet ds)
        {
            var tuyen = ds.Tables["Tuyen"].AsEnumerable().ToList();
            var tau = ds.Tables["Tau"].AsEnumerable().ToList();
            var chuyen = ds.Tables["ChuyenTau"].AsEnumerable().ToList();
            var ve = ds.Tables["Ve"].AsEnumerable().ToList();

            int tongVe = ve.Count(v => Val.Str(v["TrangThai"]) == Schema.Paid);
            int tongTien = ve.Where(v => Val.Str(v["TrangThai"]) == Schema.Paid).Sum(v => Val.Int(v["GiaBan"]));

            XElement root =
                new XElement("BaoCaoDoanhThu",
                    new XAttribute("ngayLap", DateTime.Now.ToString("yyyy-MM-dd")),
                    new XAttribute("tongVeDaBan", tongVe),
                    new XAttribute("tongDoanhThu", tongTien),
                    new XAttribute("soTuyen", tuyen.Count),
                    from t in tuyen
                    let maTuyen = Val.Str(t["MaTuyen"])
                    let chuyenTuyen = chuyen.Where(c => Val.Str(c["MaTuyen"]) == maTuyen).ToList()
                    let veTuyen = (from v in ve
                                   join c in chuyenTuyen on Val.Str(v["MaChuyen"]) equals Val.Str(c["MaChuyen"])
                                   select v).ToList()
                    let doanhThu = veTuyen.Where(v => Val.Str(v["TrangThai"]) == Schema.Paid).Sum(v => Val.Int(v["GiaBan"]))
                    orderby doanhThu descending, maTuyen
                    select new XElement("Tuyen",
                        new XAttribute("ma", maTuyen),
                        new XElement("TenTuyen", Val.Str(t["TenTuyen"])),
                        new XElement("SoChuyen", chuyenTuyen.Count),
                        new XElement("SoVeDaBan", veTuyen.Count(v => Val.Str(v["TrangThai"]) == Schema.Paid)),
                        new XElement("SoVeChuaThanhToan", veTuyen.Count(v => Val.Str(v["TrangThai"]) == Schema.Booked)),
                        new XElement("SoVeDaHuy", veTuyen.Count(v => Val.Str(v["TrangThai"]) == Schema.Cancelled)),
                        new XElement("DoanhThu", doanhThu),
                        new XElement("ChiTietChuyen",
                            from c in chuyenTuyen
                            let maChuyen = Val.Str(c["MaChuyen"])
                            let veChuyen = ve.Where(v => Val.Str(v["MaChuyen"]) == maChuyen && Val.Str(v["TrangThai"]) != Schema.Cancelled).ToList()
                            where veChuyen.Count > 0
                            orderby Val.Str(c["NgayKhoiHanh"]), Val.Str(c["GioKhoiHanh"])
                            let ta = tau.FirstOrDefault(x => Val.Str(x["MaTau"]) == Val.Str(c["MaTau"]))
                            select new XElement("Chuyen",
                                new XAttribute("ma", maChuyen),
                                new XAttribute("ngay", Val.Str(c["NgayKhoiHanh"])),
                                new XAttribute("gio", Val.Str(c["GioKhoiHanh"])),
                                new XAttribute("tau", ta == null ? "" : Val.Str(ta["TenTau"])),
                                new XAttribute("soVe", veChuyen.Count(v => Val.Str(v["TrangThai"]) == Schema.Paid)),
                                new XAttribute("doanhThu", veChuyen.Where(v => Val.Str(v["TrangThai"]) == Schema.Paid).Sum(v => Val.Int(v["GiaBan"])))))));

            return new XDocument(new XDeclaration("1.0", "utf-8", null), root);
        }
    }
}
