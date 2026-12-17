using System.Data;
using Microsoft.AspNetCore.Mvc;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages.Admin
{
    /// <summary>Bài tập 2: quản lý khách hàng, đọc/ghi file XML bằng DataSet (ReadXml / WriteXml).</summary>
    public class Bt02Model : AdminPage
    {
        static readonly TableDef D = Schema.KhachHang;
        const string File_ = "KhachHang.xml";
        public List<DataRow> Rows = new List<DataRow>();
        public Dictionary<string, string> Form = new Dictionary<string, string>();
        public string Q = "", Sort = "MaKH", Dir = "asc", NextCode = "";
        public bool Editing;
        public int Total;

        /// <summary>Đọc file XML vào DataSet rồi chuẩn hóa kiểu dữ liệu.</summary>
        static DataTable Read()
        {
            DataSet ds = new DataSet();
            lock (Repo.XmlLock) ds.ReadXml(AppConfig.DataFile(File_));
            DataTable raw = ds.Tables.Contains(D.Name) ? ds.Tables[D.Name] : D.NewTable();
            return XmlService.Normalize(raw, D);
        }

        /// <summary>Ghi DataTable ra XML bằng DataSet.WriteXml (ghi file tạm rồi thay thế).</summary>
        static void Write(DataTable dt)
        {
            DataSet ds = new DataSet(D.XmlRoot);
            DataTable copy = dt.Copy(); copy.TableName = D.Name;
            ds.Tables.Add(copy);
            string path = AppConfig.DataFile(File_);
            string tmp = path + ".tmp";
            ds.WriteXml(tmp);
            System.IO.File.Move(tmp, path, true);
        }

        public void OnGet(string q, string sort, string dir, string edit)
        {
            Flash();
            try
            {
                Q = (q ?? "").Trim();
                Sort = D.Find(sort ?? "") != null ? sort : "MaKH";
                Dir = dir == "desc" ? "desc" : "asc";
                DataTable dt = Read();
                Total = dt.Rows.Count;
                NextCode = D.NextCode(dt.AsEnumerable().Select(r => Val.Str(r["MaKH"])));
                string key = Val.NoAccent(Q);
                IEnumerable<DataRow> list = dt.AsEnumerable().Where(r => key.Length == 0 ||
                    Val.NoAccent(string.Join(" ", D.Cols.Select(c => Val.Str(r[c.Name])))).Contains(key));
                bool num = D.Find(Sort).Kind == Kind.Int;
                list = Dir == "asc"
                    ? (num ? list.OrderBy(r => Val.Int(r[Sort])) : list.OrderBy(r => Val.NoAccent(Val.Str(r[Sort]))))
                    : (num ? list.OrderByDescending(r => Val.Int(r[Sort])) : list.OrderByDescending(r => Val.NoAccent(Val.Str(r[Sort]))));
                Rows = list.ToList();
                foreach (Col c in D.Cols) Form[c.Name] = "";
                if (!string.IsNullOrEmpty(edit))
                {
                    DataRow r = dt.AsEnumerable().FirstOrDefault(x => Val.Str(x["MaKH"]) == edit);
                    if (r != null) { Editing = true; foreach (Col c in D.Cols) Form[c.Name] = Val.Str(r[c.Name]); }
                }
            }
            catch (Exception ex) { Err = "Không đọc được KhachHang.xml: " + ex.Message; }
        }

        public IActionResult OnPostSave()
        {
            try
            {
                bool isNew = F("mode") == "new";
                string ma = F("MaKH");
                lock (Repo.XmlLock)
                {
                    DataTable dt = Read();
                    if (isNew && ma.Length == 0) ma = D.NextCode(dt.AsEnumerable().Select(r => Val.Str(r["MaKH"])));
                    Func<string, string> get = c => c == "MaKH" ? ma : (c == "DiemTichLuy" && F(c).Length == 0 ? "0" : F(c));
                    string err = Validator.Check(D, get);
                    if (err.Length > 0) return Back(null, err, isNew ? null : new { edit = ma });
                    DataRow cur = dt.AsEnumerable().FirstOrDefault(r => Val.Str(r["MaKH"]) == ma);
                    if (isNew && cur != null) return Back(null, "Mã khách hàng " + ma + " đã tồn tại.");
                    if (!isNew && cur == null) return Back(null, "Không tìm thấy khách hàng " + ma + ".");
                    string sdt = get("SoDienThoai"), cccd = get("CCCD");
                    if (sdt.Length > 0 && dt.AsEnumerable().Any(r => Val.Str(r["MaKH"]) != ma && Val.Str(r["SoDienThoai"]) == sdt))
                        return Back(null, "Số điện thoại " + sdt + " đã thuộc về khách hàng khác.");
                    if (cccd.Length > 0 && dt.AsEnumerable().Any(r => Val.Str(r["MaKH"]) != ma && Val.Str(r["CCCD"]) == cccd))
                        return Back(null, "CCCD " + cccd + " đã thuộc về khách hàng khác.");
                    if (cur == null) { cur = dt.NewRow(); dt.Rows.Add(cur); }
                    foreach (Col c in D.Cols) cur[c.Name] = c.Kind == Kind.Int ? (object)Val.Int(get(c.Name)) : get(c.Name);
                    Write(dt);
                    DataTable one = D.NewTable(); one.ImportRow(cur);
                    return Back((isNew ? "Đã thêm khách hàng " : "Đã cập nhật khách hàng ") + ma + "." + Push(D, one));
                }
            }
            catch (Exception ex) { return Back(null, "Lỗi: " + ex.Message); }
        }

        public IActionResult OnPostDelete(string ma)
        {
            try
            {
                ma = (ma ?? "").Trim();
                lock (Repo.XmlLock)
                {
                    DataTable dt = Read();
                    DataRow cur = dt.AsEnumerable().FirstOrDefault(r => Val.Str(r["MaKH"]) == ma);
                    if (cur == null) return Back(null, "Không tìm thấy khách hàng " + ma + ".");
                    int ve = XmlService.LoadTable(Schema.Ve).AsEnumerable().Count(r => Val.Str(r["MaKH"]) == ma);
                    if (ve > 0) return Back(null, "Không thể xóa: khách hàng " + ma + " đã có " + ve + " vé trong hệ thống.");
                    cur.Delete(); dt.AcceptChanges();
                    Write(dt);
                }
                return Back("Đã xóa khách hàng " + ma + "." + DeleteSql(D, ma));
            }
            catch (Exception ex) { return Back(null, "Lỗi: " + ex.Message); }
        }

        public IActionResult OnPostSync()
        {
            try
            {
                SyncResult r;
                lock (Repo.XmlLock) r = DataSync.UpsertToSqlServer(D, Read(), true);
                Repo.Reset();
                return r.Failed == 0 ? Back("Đã đồng bộ bảng KhachHang lên SQL Server. " + r.Summary) : Back(null, r.Summary + " — " + string.Join("; ", r.Errors.Take(5)));
            }
            catch (Exception ex) { return Back(null, "Không đồng bộ được: " + ex.Message + " (hãy tạo CSDL ở BT12 Câu 1 trước)."); }
        }
    }
}
