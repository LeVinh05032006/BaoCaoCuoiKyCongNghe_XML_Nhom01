using System.Xml;
using System.Xml.Schema;

namespace SongXanhFerry.Core
{
    /// <summary>Kết quả kiểm tra một file XML theo lược đồ XSD.</summary>
    public class XsdResult
    {
        public string Table = "", XmlFile = "", XsdFile = "";
        public bool Exists;
        public List<string> Errors = new List<string>();
        public bool Valid { get { return Exists && Errors.Count == 0; } }
    }

    /// <summary>Kiểm tra tính hợp lệ của file XML theo lược đồ XSD trong Data/Xsd (XmlReader + XmlSchemaSet).</summary>
    public static class XsdService
    {
        public static string XsdPath(TableDef def) { return Path.Combine(AppConfig.XsdDir, def.Name + ".xsd"); }

        /// <summary>Kiểm tra một file XML (đường dẫn bất kỳ) theo lược đồ của bảng def.</summary>
        public static XsdResult ValidateFile(TableDef def, string xmlPath)
        {
            XsdResult r = new XsdResult { Table = def.Name, XmlFile = Path.GetFileName(xmlPath), XsdFile = def.Name + ".xsd" };
            string xsd = XsdPath(def);
            if (!File.Exists(xsd)) { r.Errors.Add("Không tìm thấy lược đồ " + xsd); return r; }
            if (!File.Exists(xmlPath)) { r.Errors.Add("Không tìm thấy file XML " + xmlPath); return r; }
            r.Exists = true;
            XmlSchemaSet set = new XmlSchemaSet();
            set.Add(null, xsd);
            XmlReaderSettings st = new XmlReaderSettings { ValidationType = ValidationType.Schema, Schemas = set };
            st.ValidationFlags |= XmlSchemaValidationFlags.ReportValidationWarnings;
            st.ValidationEventHandler += delegate (object o, ValidationEventArgs e)
            {
                string line = e.Exception != null ? "Dòng " + e.Exception.LineNumber + ": " : "";
                r.Errors.Add(line + e.Message);
            };
            try
            {
                using (XmlReader xr = XmlReader.Create(xmlPath, st)) { while (xr.Read()) { } }
            }
            catch (XmlException ex) { r.Errors.Add("XML không đúng cú pháp: " + ex.Message); }
            return r;
        }

        public static XsdResult ValidateData(TableDef def) { return ValidateFile(def, AppConfig.DataFile(def.XmlFile)); }

        /// <summary>Kiểm tra một XDocument trong bộ nhớ (dùng trước khi ghi file).</summary>
        public static List<string> ValidateDoc(TableDef def, System.Xml.Linq.XDocument doc)
        {
            List<string> errs = new List<string>();
            string xsd = XsdPath(def);
            if (!File.Exists(xsd)) return errs;
            XmlSchemaSet set = new XmlSchemaSet();
            set.Add(null, xsd);
            doc.Validate(set, delegate (object o, ValidationEventArgs e) { errs.Add(e.Message); });
            return errs;
        }
    }
}
