using System.Data;
using System.Text;
using System.Xml;
using Microsoft.AspNetCore.Mvc;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages.Admin
{
    /// <summary>Bài tập 1: quản lý Tuyến tàu bằng XmlDocument (DOM) + XPath.</summary>
    public class Bt01Model : AdminPage
    {
        static readonly TableDef D = Schema.Tuyen;
        const string File_ = "Tuyen.xml";
        public List<Dictionary<string, string>> Rows = new List<Dictionary<string, string>>();
        public Dictionary<string, string> Form = new Dictionary<string, string>();
        public List<(string Ma, string Ten)> Bens = new List<(string, string)>();
        public string Q = "", XPathExpr = "", XPathOut = "", Tree = "", NextCode = "";
        public bool Editing;

        static XmlDocument LoadDoc(string file)
        {
            XmlDocument d = new XmlDocument();
            lock (Repo.XmlLock) d.Load(AppConfig.DataFile(file));
            return d;
        }

        static string T(XmlNode n, string name)
        {
            XmlNode c = n.SelectSingleNode(name);
            return c == null ? "" : c.InnerText.Trim();
        }

        void Load(string q, string edit, string xp)
        {
            Q = (q ?? "").Trim();
            XmlDocument doc = LoadDoc(File_);
            string key = Val.NoAccent(Q);
            foreach (XmlNode n in doc.SelectNodes("/" + D.XmlRoot + "/" + D.Name))
            {
                Dictionary<string, string> r = new Dictionary<string, string>();
                foreach (Col c in D.Cols) r[c.Name] = T(n, c.Name);
                if (key.Length == 0 || Val.NoAccent(string.Join(" ", r.Values)).Contains(key)) Rows.Add(r);
            }
            XmlDocument ben = LoadDoc("Ben.xml");
            foreach (XmlNode n in ben.SelectNodes("/DanhSachBen/Ben")) Bens.Add((T(n, "MaBen"), T(n, "TenBen")));
            NextCode = D.NextCode(Keys(D));

            Form = new Dictionary<string, string>();
            foreach (Col c in D.Cols) Form[c.Name] = "";
            if (!string.IsNullOrEmpty(edit))
            {
                XmlNode n = doc.SelectSingleNode("/" + D.XmlRoot + "/" + D.Name + "[MaTuyen='" + edit.Replace("'", "") + "']");
                if (n != null) { Editing = true; foreach (Col c in D.Cols) Form[c.Name] = T(n, c.Name); }
            }

            // Cây DOM
            StringBuilder sb = new StringBuilder();
            int shown = 0;
            foreach (XmlNode n in doc.DocumentElement.ChildNodes)
            {
                if (shown++ >= 3) { sb.AppendLine("  ... (" + (doc.DocumentElement.ChildNodes.Count - 3) + " nút <Tuyen> khác)"); break; }
                sb.AppendLine("  <" + n.Name + ">");
                foreach (XmlNode c in n.ChildNodes) sb.AppendLine("      <" + c.Name + "> = \"" + c.InnerText + "\"");
            }
            Tree = "<" + doc.DocumentElement.Name + "> (" + doc.DocumentElement.ChildNodes.Count + " nút con)\n" + sb;

            // XPath
            XPathExpr = (xp ?? "").Trim();
            if (XPathExpr.Length > 0)
            {
                try
                {
                    XmlNodeList list = doc.SelectNodes(XPathExpr);
                    StringBuilder o = new StringBuilder();
                    o.AppendLine("Tìm thấy " + list.Count + " nút:");
                    int i = 0;
                    foreach (XmlNode n in list)
                    {
                        if (++i > 30) { o.AppendLine("..."); break; }
                        o.AppendLine(n.NodeType == XmlNodeType.Element && n.HasChildNodes && n.FirstChild.NodeType == XmlNodeType.Element
                            ? n.Name + ": " + string.Join(" | ", n.ChildNodes.Cast<XmlNode>().Select(c => c.InnerText))
                            : n.Name + ": " + n.InnerText);
                    }
                    XPathOut = o.ToString();
                }
                catch (Exception ex) { XPathOut = "Biểu thức XPath không hợp lệ: " + ex.Message; }
            }
        }

        public void OnGet(string q, string edit, string xp)
        {
            Flash();
            try { Load(q, edit, xp); } catch (Exception ex) { Err = "Không đọc được Tuyen.xml: " + ex.Message; }
        }

        public IActionResult OnPostSave()
        {
            try
            {
                bool isNew = F("mode") == "new";
                Func<string, string> g = c => F(c);
                string ma = g("MaTuyen");
                if (isNew && ma.Length == 0) ma = D.NextCode(Keys(D));
                Func<string, string> get = c => c == "MaTuyen" ? ma : g(c);
                string err = Validator.Check(D, get);
                if (err.Length > 0) return Back(null, err, isNew ? null : new { edit = ma });
                lock (Repo.XmlLock)
                {
                    XmlDocument doc = LoadDoc(File_);
                    HashSet<string> bens = new HashSet<string>(LoadDoc("Ben.xml").SelectNodes("/DanhSachBen/Ben").Cast<XmlNode>().Select(n => T(n, "MaBen")));
                    if (!bens.Contains(get("MaBenDi"))) return Back(null, "Bến đi " + get("MaBenDi") + " không tồn tại.");
                    if (!bens.Contains(get("MaBenDen"))) return Back(null, "Bến đến " + get("MaBenDen") + " không tồn tại.");
                    XmlNode cur = doc.SelectSingleNode("/DanhSachTuyen/Tuyen[MaTuyen='" + ma + "']");
                    if (isNew && cur != null) return Back(null, "Mã tuyến " + ma + " đã tồn tại.");
                    if (!isNew && cur == null) return Back(null, "Không tìm thấy tuyến " + ma + " để sửa.");
                    foreach (XmlNode n in doc.SelectNodes("/DanhSachTuyen/Tuyen"))
                        if (T(n, "MaTuyen") != ma && T(n, "MaBenDi") == get("MaBenDi") && T(n, "MaBenDen") == get("MaBenDen"))
                            return Back(null, "Đã có tuyến " + T(n, "MaTuyen") + " cùng bến đi và bến đến.");
                    if (isNew)
                    {
                        cur = doc.CreateElement("Tuyen");
                        foreach (Col c in D.Cols) cur.AppendChild(doc.CreateElement(c.Name));
                        doc.DocumentElement.AppendChild(cur);
                    }
                    foreach (Col c in D.Cols)
                    {
                        XmlNode f = cur.SelectSingleNode(c.Name);
                        if (f == null) { f = doc.CreateElement(c.Name); cur.AppendChild(f); }
                        f.InnerText = c.Kind == Kind.Int ? Val.Int(get(c.Name)).ToString() : get(c.Name);
                    }
                    SaveXml(doc, File_);
                }
                DataTable one = D.NewTable();
                DataRow r = one.NewRow();
                foreach (Col c in D.Cols) r[c.Name] = c.Kind == Kind.Int ? (object)Val.Int(get(c.Name)) : get(c.Name);
                one.Rows.Add(r);
                return Back((isNew ? "Đã thêm tuyến " : "Đã cập nhật tuyến ") + ma + "." + Push(D, one));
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
                    XmlDocument doc = LoadDoc(File_);
                    XmlNode cur = doc.SelectSingleNode("/DanhSachTuyen/Tuyen[MaTuyen='" + ma.Replace("'", "") + "']");
                    if (cur == null) return Back(null, "Không tìm thấy tuyến " + ma + ".");
                    XmlDocument ct = LoadDoc("ChuyenTau.xml");
                    int n = ct.SelectNodes("/DanhSachChuyenTau/ChuyenTau[MaTuyen='" + ma.Replace("'", "") + "']").Count;
                    if (n > 0) return Back(null, "Không thể xóa: tuyến " + ma + " đang có " + n + " chuyến tàu. Hãy xóa hoặc chuyển các chuyến đó trước.");
                    cur.ParentNode.RemoveChild(cur);
                    SaveXml(doc, File_);
                }
                return Back("Đã xóa tuyến " + ma + "." + DeleteSql(D, ma));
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
                return r.Failed == 0 ? Back("Đã đồng bộ bảng Tuyen lên SQL Server. " + r.Summary) : Back(null, r.Summary + " — " + string.Join("; ", r.Errors.Take(5)));
            }
            catch (Exception ex) { return Back(null, "Không đồng bộ được: " + ex.Message + " (hãy tạo CSDL ở BT12 Câu 1 trước)."); }
        }
    }
}
