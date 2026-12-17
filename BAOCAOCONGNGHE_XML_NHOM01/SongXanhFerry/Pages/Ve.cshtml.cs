using Microsoft.AspNetCore.Mvc.RazorPages;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages
{
    public class VeModel : PageModel
    {
        public List<TicketView> Tickets = new List<TicketView>();
        public bool Fresh;
        public string Sdt = "";

        public void OnGet(string ma, string sdt, int? moi)
        {
            Sdt = (sdt ?? "").Trim();
            string[] codes = (ma ?? "").Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (codes.Length > 0) Tickets = Ferry.FindTickets(Sdt, codes);
            Fresh = moi == 1 && Tickets.Count > 0;
        }

        /// <summary>Dải vạch mã vạch giả lập, sinh ra từ mã vé (cùng mã vé luôn cho cùng hình).</summary>
        public static List<int> Bars(string code)
        {
            List<int> w = new List<int>();
            for (int rep = 0; rep < 4; rep++)
                foreach (char c in code ?? "")
                {
                    w.Add(1 + (c + rep) % 3);
                    w.Add(1 + ((c / 3) + rep * 2) % 4);
                }
            return w;
        }
    }
}
