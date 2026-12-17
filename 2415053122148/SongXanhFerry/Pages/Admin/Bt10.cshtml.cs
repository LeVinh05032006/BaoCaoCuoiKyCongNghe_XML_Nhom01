using System.Data;
using System.Xml.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages.Admin
{
    /// <summary>Bài tập 10: đọc file XML (chọn sẵn hoặc tải lên), kiểm tra dữ liệu rồi lưu vào SQL Server.</summary>
    public class Bt10Model : AdminPage
    {
        const string Tam = "_tam_import.xml";
        public List<(string Value, string Text)> Sources = new List<(string, string)>();
        public string Source = "KhachHang_Import.xml";
        public TableDef Def;
        public DataTable Data;
        public string[] Errors = new string[0];
        public bool CoXem;

        void LoadSources()
        {
            Sources.Clear();
            foreach (TableDef d in Schema.All) Sources.Add(("D:" + d.XmlFile, "Dữ liệu website · " + d.XmlFile));
            if (System.IO.File.Exists(AppConfig.DataFile("KhachHang_Import.xml"))) Sources.Add(("D:KhachHang_Import.xml", "File mẫu · KhachHang_Import.xml (có dòng lỗi để thử kiểm tra)"));
            foreach (string f in System.IO.Directory.GetFiles(ExportDir, "*.xml").OrderBy(x => x))
            {
                string n = System.IO.Path.GetFileName(f);
                if (n == Tam) continue;
                Sources.Add(("E:" + n, "Đã xuất · Export/" + n));
            }
            if (System.IO.File.Exists(System.IO.Path.Combine(ExportDir, Tam))) Sources.Add(("U:", "File bạn vừa tải lên"));
        }

        string ResolvePath(string src)
        {
            var hit = Sources.FirstOrDefault(s => s.Value == src);
            if (hit.Value == null) return null;
            if (src.StartsWith("D:")) return AppConfig.DataFile(src.Substring(2));
            if (src.StartsWith("E:")) return System.IO.Path.Combine(ExportDir, src.Substring(2));
            return System.IO.Path.Combine(ExportDir, Tam);
        }

        /// <summary>Đọc file, nhận diện bảng theo tên phần tử gốc, kiểm tra từng dòng.</summary>
        bool Read(string src)
        {
            string path = ResolvePath(src);
            if (path == null || !System.IO.File.Exists(path)) { Err = "Không tìm thấy nguồn dữ liệu đã chọn."; return false; }
            XDocument doc;
            try { doc = XDocument.Load(path); }
            catch (Exception ex) { Err = "File không phải XML hợp lệ: " + ex.Message; return false; }
            string root = doc.Root == null ? "" : doc.Root.Name.LocalName;
            Def = Schema.All.FirstOrDefault(d => d.XmlRoot == root);
            if (Def == null) { Err = "Không nhận diện được bảng dữ liệu. Phần tử gốc phải là một trong: " + string.Join(", ", Schema.All.Select(d => d.XmlRoot)) + "."; return false; }
            Data = XmlService.XmlToTable(doc, Def);
            Errors = Validator.CheckTable(Def, Data);
            Source = src; CoXem = true;
            return true;
        }

        public void OnGet() { Flash(); LoadSources(); }

        public IActionResult OnPostXem(IFormFile tep)
        {
            try
            {
                string src = F("nguon");
                if (tep != null && tep.Length > 0)
                {
                    if (tep.Length > 5 * 1024 * 1024) { LoadSources(); Err = "File quá lớn (tối đa 5 MB)."; return Page(); }
                    if (!tep.FileName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)) { LoadSources(); Err = "Chỉ nhận file .xml."; return Page(); }
                    using (var s = tep.OpenReadStream()) { try { XDocument.Load(s); } catch (Exception ex) { LoadSources(); Err = "File không phải XML hợp lệ: " + ex.Message; return Page(); } }
                    using (var s = tep.OpenReadStream()) using (var o = System.IO.File.Create(System.IO.Path.Combine(ExportDir, Tam))) s.CopyTo(o);
                    src = "U:";
                }
                LoadSources();
                Read(src);
            }
            catch (Exception ex) { LoadSources(); Err = "Lỗi: " + ex.Message; }
            return Page();
        }

        public IActionResult OnPostLuu()
        {
            LoadSources();
            try
            {
                if (!Read(F("nguon"))) return Page();
                int bad = Errors.Count(e => e.Length > 0);
                bool skipBad = F("boqua") == "1";
                if (bad > 0 && !skipBad) { Err = "File có " + bad + " dòng lỗi. Hãy sửa file hoặc chọn “Bỏ qua các dòng lỗi và chỉ lưu dòng hợp lệ”."; return Page(); }
                DataTable ok = Data.Clone();
                for (int i = 0; i < Data.Rows.Count; i++) if (Errors[i].Length == 0) ok.ImportRow(Data.Rows[i]);
                if (ok.Rows.Count == 0) { Err = "Không có dòng hợp lệ nào để lưu."; return Page(); }
                SyncResult r = DataSync.UpsertToSqlServer(Def, ok, F("capnhat") == "1");
                Repo.Reset();
                if (r.Failed == 0) Msg = "Đã lưu vào bảng " + Def.Name + " trong SQL Server. " + r.Summary + (bad > 0 ? " (đã bỏ qua " + bad + " dòng lỗi dữ liệu)" : "");
                else Err = r.Summary + " — " + string.Join("; ", r.Errors.Take(5));
            }
            catch (Exception ex) { Err = "Không lưu được vào SQL Server: " + ex.Message + " — hãy tạo CSDL ở BT12 Câu 1 trước."; }
            return Page();
        }
    }
}
