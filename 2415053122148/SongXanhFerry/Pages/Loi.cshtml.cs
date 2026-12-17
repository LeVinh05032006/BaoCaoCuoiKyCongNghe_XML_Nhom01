using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SongXanhFerry.Pages
{
    [IgnoreAntiforgeryToken]
    public class LoiModel : PageModel
    {
        public int Code = 500;
        public string Title = "Đã xảy ra lỗi", Detail = "";

        public void OnGet(int? code)
        {
            Code = code ?? 500;
            Exception ex = HttpContext.Features.Get<IExceptionHandlerFeature>()?.Error;
            if (ex != null) { Code = 500; Detail = ex.Message; }
            if (Code == 404) { Title = "Không tìm thấy trang"; Detail = "Đường dẫn bạn truy cập không tồn tại hoặc chuyến tàu/vé đã bị xóa."; }
            Response.StatusCode = Code;
        }

        public void OnPost(int? code) { OnGet(code); }
    }
}
