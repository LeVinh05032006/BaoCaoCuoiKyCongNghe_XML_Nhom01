using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages
{
    public class TraCuuModel : PageModel
    {
        public List<TicketView> Tickets = new List<TicketView>();
        public bool Searched;
        public string Sdt = "", MaVe = "", Message = "", Error = "";

        public void OnGet(string sdt, string ma)
        {
            Search(sdt, ma);
        }

        public IActionResult OnPostHuy(string maVe, string sdt)
        {
            string err = Ferry.Cancel(maVe, sdt);
            if (err.Length == 0) Message = "Đã hủy vé " + maVe + ". Ghế đã được trả lại để khách khác có thể đặt.";
            else Error = err;
            Search(sdt, null);
            return Page();
        }

        void Search(string sdt, string ma)
        {
            Sdt = (sdt ?? "").Trim();
            MaVe = (ma ?? "").Trim();
            if (Sdt.Length == 0) return;
            Searched = true;
            Tickets = Ferry.FindTickets(Sdt, MaVe.Length > 0 ? new[] { MaVe } : null);
        }
    }
}
