using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages.Admin
{
    public class DangXuatModel : PageModel
    {
        public IActionResult OnGet() { return RedirectToPage("/Admin/DangNhap"); }
        public async Task<IActionResult> OnPostAsync()
        {
            await HttpContext.SignOutAsync(AdminAuth.Scheme);
            return RedirectToPage("/Admin/DangNhap");
        }
    }
}
