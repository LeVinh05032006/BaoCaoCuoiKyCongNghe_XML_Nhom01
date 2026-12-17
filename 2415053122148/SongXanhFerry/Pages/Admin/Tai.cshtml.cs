using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages.Admin
{
    /// <summary>Tải / xem file trong thư mục Data/Export (chỉ nhận tên file đơn giản, không cho đi ra ngoài thư mục).</summary>
    public class TaiModel : PageModel
    {
        public IActionResult OnGet(string f, bool xem)
        {
            if (string.IsNullOrWhiteSpace(f) || !Regex.IsMatch(f, @"^[A-Za-z0-9_\-]+\.(xml|html|sql)$")) return NotFound();
            string path = Path.Combine(AdminPage.ExportDir, f);
            if (!System.IO.File.Exists(path)) return NotFound();
            string ext = Path.GetExtension(f).ToLowerInvariant();
            string type = ext == ".html" ? "text/html; charset=utf-8" : ext == ".xml" ? "application/xml; charset=utf-8" : "text/plain; charset=utf-8";
            byte[] data = System.IO.File.ReadAllBytes(path);
            if (xem) return File(data, type);
            return File(data, type, f);
        }
    }
}
