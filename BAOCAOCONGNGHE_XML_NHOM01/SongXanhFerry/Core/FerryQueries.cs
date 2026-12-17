using System.Data;
using System.Xml.Linq;

namespace SongXanhFerry.Core
{
    public class QueryDef
    {
        public string Name;
        public string Description;
        public string ParamLabel;      // null = không có tham số
        public string ParamDefault;
        public string Code;            // đoạn mã LINQ hiển thị cho người học
        public Func<string, DataTable> Run;
    }

    /// <summary>Bài tập 6: các truy vấn LINQ to XML trên Tuyen.xml, ChuyenTau.xml, Ve.xml, KhachHang.xml...</summary>
    public static class FerryQueries
    {
        static string S(XElement e, string n) { return ((string)e.Element(n) ?? "").Trim(); }
        static int I(XElement e, string n) { return Val.Int(S(e, n)); }

        static DataTable Tbl(string spec)
        {
            DataTable t = new DataTable();
            foreach (string part in spec.Split(','))
            {
                string[] kv = part.Split(':');
                t.Columns.Add(kv[0], kv[1] == "i" ? typeof(int) : typeof(string));
            }
            return t;
        }

        class Docs
        {
            public XDocument Tuyen = XmlService.LoadData("Tuyen.xml");
            public XDocument Tau = XmlService.LoadData("Tau.xml");
            public XDocument Chuyen = XmlService.LoadData("ChuyenTau.xml");
            public XDocument KH = XmlService.LoadData("KhachHang.xml");
            public XDocument Ve = XmlService.LoadData("Ve.xml");
        }

        public static readonly List<QueryDef> All = new List<QueryDef>
        {
            new QueryDef {
                Name = "1. Danh sách tuyến, xa nhất trước (orderby)",
                Description = "Sắp xếp các tuyến theo khoảng cách giảm dần.",
                Code =
@"var q = from t in doc.Root.Elements(""Tuyen"")
        orderby (int)t.Element(""KhoangCach"") descending
        select t;",
                Run = delegate(string arg) {
                    Docs d = new Docs();
                    DataTable t = Tbl("Mã tuyến:s,Tên tuyến:s,Khoảng cách (km):i,Thời gian (phút):i");
                    var q = from x in d.Tuyen.Root.Elements("Tuyen")
                            orderby I(x,"KhoangCach") descending, S(x,"MaTuyen")
                            select x;
                    foreach (XElement x in q) t.Rows.Add(S(x,"MaTuyen"), S(x,"TenTuyen"), I(x,"KhoangCach"), I(x,"ThoiGian"));
                    return t; } },

            new QueryDef {
                Name = "2. Tìm tuyến theo tên (where + Contains, không phân biệt dấu)",
                Description = "Lọc các tuyến có tên chứa từ khóa, gõ có dấu hay không dấu đều được.",
                ParamLabel = "Từ khóa", ParamDefault = "ly son",
                Code =
@"string key = Val.NoAccent(txtThamSo.Text);
var q = from t in doc.Root.Elements(""Tuyen"")
        where Val.NoAccent((string)t.Element(""TenTuyen"")).Contains(key)
        select t;",
                Run = delegate(string arg) {
                    Docs d = new Docs();
                    string key = Val.NoAccent((arg ?? "").Trim());
                    DataTable t = Tbl("Mã tuyến:s,Tên tuyến:s,Khoảng cách (km):i,Mô tả:s");
                    var q = from x in d.Tuyen.Root.Elements("Tuyen")
                            where Val.NoAccent(S(x,"TenTuyen")).Contains(key)
                            select x;
                    foreach (XElement x in q) t.Rows.Add(S(x,"MaTuyen"), S(x,"TenTuyen"), I(x,"KhoangCach"), S(x,"MoTa"));
                    return t; } },

            new QueryDef {
                Name = "3. Các chuyến tàu trong một ngày (join + where + orderby)",
                Description = "Ghép ChuyenTau với Tuyen và Tau để liệt kê các chuyến của ngày được chọn theo giờ khởi hành.",
                ParamLabel = "Ngày (yyyy-MM-dd)", ParamDefault = "2026-11-01",
                Code =
@"var q = from c in chuyen.Root.Elements(""ChuyenTau"")
        where (string)c.Element(""NgayKhoiHanh"") == ngay
        join t in tuyen.Root.Elements(""Tuyen"") on (string)c.Element(""MaTuyen"") equals (string)t.Element(""MaTuyen"")
        join a in tau.Root.Elements(""Tau"") on (string)c.Element(""MaTau"") equals (string)a.Element(""MaTau"")
        orderby (string)c.Element(""GioKhoiHanh"")
        select new { c, t, a };",
                Run = delegate(string arg) {
                    Docs d = new Docs();
                    string ngay = (arg ?? "").Trim();
                    DataTable t = Tbl("Mã chuyến:s,Giờ:s,Tuyến:s,Tàu:s,Giá vé:s,Trạng thái:s");
                    var q = from c in d.Chuyen.Root.Elements("ChuyenTau")
                            where S(c,"NgayKhoiHanh") == ngay
                            join tu in d.Tuyen.Root.Elements("Tuyen") on S(c,"MaTuyen") equals S(tu,"MaTuyen")
                            join a in d.Tau.Root.Elements("Tau") on S(c,"MaTau") equals S(a,"MaTau")
                            orderby S(c,"GioKhoiHanh"), S(c,"MaChuyen")
                            select new { c, tu, a };
                    foreach (var r in q) t.Rows.Add(S(r.c,"MaChuyen"), S(r.c,"GioKhoiHanh"), S(r.tu,"TenTuyen"), S(r.a,"TenTau"), Val.Money(S(r.c,"GiaVe")), S(r.c,"TrangThai"));
                    return t; } },

            new QueryDef {
                Name = "4. Số chuyến và giá vé trung bình theo tuyến (group by)",
                Description = "Gom các chuyến theo tuyến, đếm số chuyến và tính giá vé trung bình.",
                Code =
@"var q = from c in chuyen.Root.Elements(""ChuyenTau"")
        group c by (string)c.Element(""MaTuyen"") into g
        orderby g.Count() descending
        select new { Tuyen = g.Key, SoChuyen = g.Count(),
                     GiaTB = g.Average(x => (int)x.Element(""GiaVe"")) };",
                Run = delegate(string arg) {
                    Docs d = new Docs();
                    DataTable t = Tbl("Mã tuyến:s,Tên tuyến:s,Số chuyến:i,Giá vé trung bình:s");
                    var q = from c in d.Chuyen.Root.Elements("ChuyenTau")
                            group c by S(c,"MaTuyen") into g
                            orderby g.Count() descending, g.Key
                            select new { Ma = g.Key, SoChuyen = g.Count(), GiaTB = g.Average(x => I(x,"GiaVe")) };
                    foreach (var r in q)
                    {
                        XElement tu = d.Tuyen.Root.Elements("Tuyen").FirstOrDefault(x => S(x,"MaTuyen") == r.Ma);
                        t.Rows.Add(r.Ma, tu == null ? "" : S(tu,"TenTuyen"), r.SoChuyen, Val.Money((int)Math.Round(r.GiaTB)));
                    }
                    return t; } },

            new QueryDef {
                Name = "5. Doanh thu theo tuyến (join + group by + sum)",
                Description = "Cộng giá bán của các vé đã thanh toán theo từng tuyến.",
                Code =
@"var q = from v in ve.Root.Elements(""Ve"")
        where (string)v.Element(""TrangThai"") == ""Đã thanh toán""
        join c in chuyen.Root.Elements(""ChuyenTau"") on (string)v.Element(""MaChuyen"") equals (string)c.Element(""MaChuyen"")
        group v by (string)c.Element(""MaTuyen"") into g
        orderby g.Sum(x => (int)x.Element(""GiaBan"")) descending
        select new { Tuyen = g.Key, SoVe = g.Count(), Tien = g.Sum(x => (int)x.Element(""GiaBan"")) };",
                Run = delegate(string arg) {
                    Docs d = new Docs();
                    DataTable t = Tbl("Mã tuyến:s,Tên tuyến:s,Số vé đã bán:i,Doanh thu:s");
                    var q = from v in d.Ve.Root.Elements("Ve")
                            where S(v,"TrangThai") == Schema.Paid
                            join c in d.Chuyen.Root.Elements("ChuyenTau") on S(v,"MaChuyen") equals S(c,"MaChuyen")
                            group v by S(c,"MaTuyen") into g
                            orderby g.Sum(x => I(x,"GiaBan")) descending, g.Key
                            select new { Ma = g.Key, SoVe = g.Count(), Tien = g.Sum(x => I(x,"GiaBan")) };
                    foreach (var r in q)
                    {
                        XElement tu = d.Tuyen.Root.Elements("Tuyen").FirstOrDefault(x => S(x,"MaTuyen") == r.Ma);
                        t.Rows.Add(r.Ma, tu == null ? "" : S(tu,"TenTuyen"), r.SoVe, Val.Money(r.Tien));
                    }
                    return t; } },

            new QueryDef {
                Name = "6. Top khách hàng chi tiêu nhiều nhất (join + group + Take)",
                Description = "Tổng tiền các vé đã thanh toán của từng khách, lấy N khách đứng đầu.",
                ParamLabel = "Số khách (N)", ParamDefault = "3",
                Code =
@"int n = int.Parse(txtThamSo.Text);
var q = (from v in ve.Root.Elements(""Ve"")
         where (string)v.Element(""TrangThai"") == ""Đã thanh toán""
         join k in kh.Root.Elements(""KhachHang"") on (string)v.Element(""MaKH"") equals (string)k.Element(""MaKH"")
         group v by new { Ma = (string)k.Element(""MaKH""), Ten = (string)k.Element(""HoTen"") } into g
         orderby g.Sum(x => (int)x.Element(""GiaBan"")) descending
         select new { g.Key.Ma, g.Key.Ten, SoVe = g.Count(), Tien = g.Sum(x => (int)x.Element(""GiaBan"")) }).Take(n);",
                Run = delegate(string arg) {
                    Docs d = new Docs();
                    int n = Math.Max(1, Math.Min(50, Val.Int(arg)));
                    DataTable t = Tbl("Hạng:i,Mã KH:s,Họ tên:s,Số vé:i,Tổng chi tiêu:s");
                    var q = (from v in d.Ve.Root.Elements("Ve")
                             where S(v,"TrangThai") == Schema.Paid
                             join k in d.KH.Root.Elements("KhachHang") on S(v,"MaKH") equals S(k,"MaKH")
                             group v by new { Ma = S(k,"MaKH"), Ten = S(k,"HoTen") } into g
                             orderby g.Sum(x => I(x,"GiaBan")) descending, g.Key.Ma
                             select new { g.Key.Ma, g.Key.Ten, SoVe = g.Count(), Tien = g.Sum(x => I(x,"GiaBan")) }).Take(n);
                    int rank = 0;
                    foreach (var r in q) t.Rows.Add(++rank, r.Ma, r.Ten, r.SoVe, Val.Money(r.Tien));
                    return t; } },

            new QueryDef {
                Name = "7. Chuyến còn nhiều chỗ trống nhất trong ngày (let + orderby)",
                Description = "Tính số ghế còn trống = sức chứa của tàu − số vé chưa hủy, lấy các chuyến còn nhiều chỗ nhất.",
                ParamLabel = "Ngày (yyyy-MM-dd)", ParamDefault = "2026-11-01",
                Code =
@"var q = from c in chuyen.Root.Elements(""ChuyenTau"")
        where (string)c.Element(""NgayKhoiHanh"") == ngay
        join a in tau.Root.Elements(""Tau"") on (string)c.Element(""MaTau"") equals (string)a.Element(""MaTau"")
        let sucChua = (int)a.Element(""SoHang"") * (int)a.Element(""SoCot"")
        let daBan = ve.Root.Elements(""Ve"").Count(v => (string)v.Element(""MaChuyen"") == (string)c.Element(""MaChuyen"")
                                                    && (string)v.Element(""TrangThai"") != ""Đã hủy"")
        orderby sucChua - daBan descending
        select new { c, a, sucChua, daBan };",
                Run = delegate(string arg) {
                    Docs d = new Docs();
                    string ngay = (arg ?? "").Trim();
                    DataTable t = Tbl("Mã chuyến:s,Giờ:s,Tàu:s,Sức chứa:i,Đã bán:i,Còn trống:i");
                    var q = from c in d.Chuyen.Root.Elements("ChuyenTau")
                            where S(c,"NgayKhoiHanh") == ngay
                            join a in d.Tau.Root.Elements("Tau") on S(c,"MaTau") equals S(a,"MaTau")
                            let sucChua = I(a,"SoHang") * I(a,"SoCot")
                            let daBan = d.Ve.Root.Elements("Ve").Count(v => S(v,"MaChuyen") == S(c,"MaChuyen") && S(v,"TrangThai") != Schema.Cancelled)
                            orderby sucChua - daBan descending, S(c,"GioKhoiHanh")
                            select new { c, a, sucChua, daBan };
                    foreach (var r in q.Take(8)) t.Rows.Add(S(r.c,"MaChuyen"), S(r.c,"GioKhoiHanh"), S(r.a,"TenTau"), r.sucChua, r.daBan, r.sucChua - r.daBan);
                    return t; } },

            new QueryDef {
                Name = "8. Thống kê vé theo trạng thái (group by)",
                Description = "Đếm số vé và tổng tiền theo từng trạng thái: đã thanh toán, đã đặt, đã hủy.",
                Code =
@"var q = from v in ve.Root.Elements(""Ve"")
        group v by (string)v.Element(""TrangThai"") into g
        select new { TrangThai = g.Key, SoVe = g.Count(),
                     Tien = g.Sum(x => (int)x.Element(""GiaBan"")) };",
                Run = delegate(string arg) {
                    Docs d = new Docs();
                    DataTable t = Tbl("Trạng thái:s,Số vé:i,Tổng tiền:s");
                    var q = from v in d.Ve.Root.Elements("Ve")
                            group v by S(v,"TrangThai") into g
                            orderby g.Count() descending
                            select new { TT = g.Key, SoVe = g.Count(), Tien = g.Sum(x => I(x,"GiaBan")) };
                    foreach (var r in q) t.Rows.Add(r.TT, r.SoVe, Val.Money(r.Tien));
                    return t; } },

            new QueryDef {
                Name = "9. Khách hàng chưa đặt vé nào (Any / left join)",
                Description = "Tìm các khách hàng không xuất hiện trong bảng vé.",
                Code =
@"var q = from k in kh.Root.Elements(""KhachHang"")
        where !ve.Root.Elements(""Ve"").Any(v => (string)v.Element(""MaKH"") == (string)k.Element(""MaKH""))
        select k;",
                Run = delegate(string arg) {
                    Docs d = new Docs();
                    DataTable t = Tbl("Mã KH:s,Họ tên:s,Số điện thoại:s,Điểm tích lũy:i");
                    var q = from k in d.KH.Root.Elements("KhachHang")
                            where !d.Ve.Root.Elements("Ve").Any(v => S(v,"MaKH") == S(k,"MaKH"))
                            orderby S(k,"MaKH")
                            select k;
                    foreach (XElement k in q) t.Rows.Add(S(k,"MaKH"), S(k,"HoTen"), S(k,"SoDienThoai"), I(k,"DiemTichLuy"));
                    return t; } },

            new QueryDef {
                Name = "10. Chuyến tạm dừng khai thác (where + join)",
                Description = "Liệt kê các chuyến bị tạm dừng (thời tiết xấu) kèm tuyến và tàu phụ trách.",
                Code =
@"var q = from c in chuyen.Root.Elements(""ChuyenTau"")
        where (string)c.Element(""TrangThai"") == ""Tạm dừng""
        join t in tuyen.Root.Elements(""Tuyen"") on (string)c.Element(""MaTuyen"") equals (string)t.Element(""MaTuyen"")
        join a in tau.Root.Elements(""Tau"") on (string)c.Element(""MaTau"") equals (string)a.Element(""MaTau"")
        orderby (string)c.Element(""NgayKhoiHanh""), (string)c.Element(""GioKhoiHanh"")
        select new { c, t, a };",
                Run = delegate(string arg) {
                    Docs d = new Docs();
                    DataTable t = Tbl("Mã chuyến:s,Ngày:s,Giờ:s,Tuyến:s,Tàu:s");
                    var q = from c in d.Chuyen.Root.Elements("ChuyenTau")
                            where S(c,"TrangThai") == "Tạm dừng"
                            join tu in d.Tuyen.Root.Elements("Tuyen") on S(c,"MaTuyen") equals S(tu,"MaTuyen")
                            join a in d.Tau.Root.Elements("Tau") on S(c,"MaTau") equals S(a,"MaTau")
                            orderby S(c,"NgayKhoiHanh"), S(c,"GioKhoiHanh")
                            select new { c, tu, a };
                    foreach (var r in q) t.Rows.Add(S(r.c,"MaChuyen"), Val.ShowDate(S(r.c,"NgayKhoiHanh")), S(r.c,"GioKhoiHanh"), S(r.tu,"TenTuyen"), S(r.a,"TenTau"));
                    return t; } },
        };
    }
}
