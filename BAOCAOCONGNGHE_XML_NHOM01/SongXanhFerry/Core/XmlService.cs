using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Xsl;

namespace SongXanhFerry.Core
{
    /// <summary>Đọc/ghi XML, chuyển DataTable ⇄ XML, chuyển XML sang HTML bằng XSLT.</summary>
    public static class XmlService
    {
        /// <summary>DataTable -> XDocument: &lt;DanhSachXxx&gt;&lt;Xxx&gt;...&lt;/Xxx&gt;&lt;/DanhSachXxx&gt;</summary>
        public static XDocument TableToXml(DataTable dt, TableDef def)
        {
            XElement root = new XElement(def.XmlRoot);
            foreach (DataRow r in dt.Rows)
            {
                XElement item = new XElement(def.Name);
                foreach (Col c in def.Cols)
                {
                    object v = dt.Columns.Contains(c.Name) ? r[c.Name] : null;
                    string text;
                    if (c.Kind == Kind.Int) text = Val.Int(v).ToString();
                    else if (c.Kind == Kind.Date) text = Val.Date(v);
                    else text = Val.Str(v);
                    item.Add(new XElement(c.Name, text));
                }
                root.Add(item);
            }
            return new XDocument(new XDeclaration("1.0", "utf-8", null), root);
        }

        /// <summary>XDocument -> DataTable đúng kiểu theo định nghĩa bảng.</summary>
        public static DataTable XmlToTable(XDocument doc, TableDef def)
        {
            DataTable dt = def.NewTable();
            foreach (XElement e in doc.Descendants(def.Name).Where(x => x.HasElements))
            {
                DataRow row = dt.NewRow();
                foreach (Col c in def.Cols)
                {
                    string s = ((string)e.Element(c.Name) ?? "").Trim();
                    if (c.Kind == Kind.Int) row[c.Name] = Val.Int(s);
                    else if (c.Kind == Kind.Date) row[c.Name] = Val.Date(s);
                    else row[c.Name] = s;
                }
                dt.Rows.Add(row);
            }
            return dt;
        }

        /// <summary>Chuẩn hóa DataTable đọc từ CSDL (MySQL/SQL Server) về đúng kiểu string/int theo định nghĩa bảng.</summary>
        public static DataTable Normalize(DataTable raw, TableDef def)
        {
            DataTable t = def.NewTable();
            foreach (DataRow r in raw.Rows)
            {
                DataRow n = t.NewRow();
                foreach (Col c in def.Cols)
                {
                    object v = raw.Columns.Contains(c.Name) ? r[c.Name] : null;
                    if (c.Kind == Kind.Int) n[c.Name] = Val.Int(v);
                    else if (c.Kind == Kind.Date) n[c.Name] = Val.Date(v);
                    else n[c.Name] = Val.Str(v);
                }
                t.Rows.Add(n);
            }
            return t;
        }

        public static string DataPath(string fileName) { return AppConfig.DataFile(fileName); }

        public static XDocument LoadData(string fileName)
        {
            string p = DataPath(fileName);
            if (!File.Exists(p)) throw new FileNotFoundException("Không tìm thấy file dữ liệu: " + p);
            return XDocument.Load(p);
        }

        public static DataTable LoadTable(TableDef def)
        {
            return XmlToTable(LoadData(def.Name + ".xml"), def);
        }

        /// <summary>Lưu an toàn: ghi ra file tạm rồi thay thế file thật, tránh hỏng file nếu bị ngắt giữa chừng.</summary>
        public static void Save(XDocument doc, string path)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = path + ".tmp";
            doc.Save(tmp);
            File.Move(tmp, path, true);
        }

        /// <summary>Chuyển XML sang chuỗi HTML bằng XSLT (dùng để hiển thị trực tiếp trên trang web).</summary>
        public static string TransformToString(string xmlPath, string xsltPath, IDictionary<string, object> args)
        {
            if (!File.Exists(xmlPath)) throw new FileNotFoundException("Không tìm thấy file XML: " + xmlPath);
            if (!File.Exists(xsltPath)) throw new FileNotFoundException("Không tìm thấy file XSLT: " + xsltPath);
            XslCompiledTransform xslt = new XslCompiledTransform();
            xslt.Load(xsltPath);
            XsltArgumentList al = new XsltArgumentList();
            if (args != null) foreach (KeyValuePair<string, object> kv in args) al.AddParam(kv.Key, "", kv.Value);
            using (StringWriter sw = new StringWriter())
            {
                using (XmlReader reader = XmlReader.Create(xmlPath))
                using (XmlWriter writer = XmlWriter.Create(sw, xslt.OutputSettings))
                    xslt.Transform(reader, al, writer);
                return sw.ToString();
            }
        }

        public static string Pretty(XNode node) { return node.ToString(); }

        /// <summary>Chuyển XML sang HTML bằng XSLT, có thể truyền tham số.</summary>
        public static void Transform(string xmlPath, string xsltPath, string htmlPath, IDictionary<string, object> args)
        {
            if (!File.Exists(xmlPath)) throw new FileNotFoundException("Không tìm thấy file XML: " + xmlPath);
            if (!File.Exists(xsltPath)) throw new FileNotFoundException("Không tìm thấy file XSLT: " + xsltPath);
            XslCompiledTransform xslt = new XslCompiledTransform();
            xslt.Load(xsltPath);
            XsltArgumentList al = new XsltArgumentList();
            if (args != null) foreach (KeyValuePair<string, object> kv in args) al.AddParam(kv.Key, "", kv.Value);
            string dir = Path.GetDirectoryName(htmlPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            using (XmlReader reader = XmlReader.Create(xmlPath))
            using (XmlWriter writer = XmlWriter.Create(htmlPath, xslt.OutputSettings))
            {
                xslt.Transform(reader, al, writer);
            }
        }
    }
}
