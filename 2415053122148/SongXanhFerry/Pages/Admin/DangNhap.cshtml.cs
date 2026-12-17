using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages.Admin
{
    /// <summary>Đăng nhập quản trị viên.</summary>
    public class DangNhapModel : PageModel
    {
        public string Err = "";
        public string User = "";
        [BindProperty(SupportsGet = true)] public string ReturnUrl { get; set; }

        public IActionResult OnGet()
        {
            if (User_Ok()) return LocalRedirect(Target());
            return Page();
        }

        bool User_Ok() { return HttpContext.User.Identity != null && HttpContext.User.Identity.IsAuthenticated; }

        string Target()
        {
            string r = ReturnUrl ?? "";
            return r.StartsWith("/") && !r.StartsWith("//") && !r.StartsWith("/\\") && !r.StartsWith("/Admin/DangNhap", StringComparison.OrdinalIgnoreCase) ? r : "/Admin";
        }

        public async Task<IActionResult> OnPostAsync()
        {
            string ip = HttpContext.Connection.RemoteIpAddress == null ? "" : HttpContext.Connection.RemoteIpAddress.ToString();
            User = (Request.Form["user"].ToString() ?? "").Trim();
            string pass = Request.Form["pass"].ToString() ?? "";
            int wait = AdminAuth.LockedSeconds(ip);
            if (wait > 0) { Err = "Nhập sai quá nhiều lần. Vui lòng thử lại sau " + wait + " giây."; return Page(); }
            if (!AdminAuth.Check(User, pass))
            {
                int left = AdminAuth.Fail(ip);
                Err = left > 0 ? "Sai tên đăng nhập hoặc mật khẩu. Còn " + left + " lần thử." : "Nhập sai quá nhiều lần. Tài khoản bị khóa tạm 5 phút.";
                return Page();
            }
            AdminAuth.Ok(ip);
            ClaimsIdentity id = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, AdminAuth.User), new Claim(ClaimTypes.Role, "Admin") }, AdminAuth.Scheme);
            await HttpContext.SignInAsync(AdminAuth.Scheme, new ClaimsPrincipal(id), new AuthenticationProperties { IsPersistent = false });
            return LocalRedirect(Target());
        }
    }
}
