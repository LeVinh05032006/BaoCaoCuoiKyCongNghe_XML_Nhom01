using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages.Admin
{
    /// <summary>Bài tập 8: tìm kiếm trực tiếp (gõ đến đâu lọc đến đó) trên dữ liệu XML.</summary>
    public class Bt08Model : AdminPage
    {
        public static readonly string[] Tables = { "Tuyen", "Tau", "KhachHang", "ChuyenTau", "Ve" };

        public void OnGet() { Flash(); }

        public IActionResult OnGetSearch(string t, string q)
        {
            TableDef d = Schema.Get(t ?? "");
            if (d == null || !Tables.Contains(d.Name)) return BadRequest();
            string[] tokens = Val.NoAccent((q ?? "").Trim()).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            List<string[]> rows = new List<string[]>();
            int total = 0;
            lock (Repo.XmlLock)
            {
                XDocument doc = XmlService.LoadData(d.XmlFile);
                foreach (XElement e in doc.Root.Elements(d.Name))
                {
                    total++;
                    string[] vals = d.Cols.Select(c => ((string)e.Element(c.Name) ?? "").Trim()).ToArray();
                    string hay = Val.NoAccent(string.Join(" ", vals));
                    if (tokens.All(k => hay.Contains(k))) rows.Add(vals);
                }
            }
            int count = rows.Count;
            return new JsonResult(new { cols = d.Cols.Select(c => c.Caption), rows = rows.Take(200), count, total, limited = count > 200 });
        }
    }
}
