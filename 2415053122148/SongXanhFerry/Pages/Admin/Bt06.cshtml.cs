using System.Data;
using SongXanhFerry.Core;

namespace SongXanhFerry.Pages.Admin
{
    /// <summary>Bài tập 6: truy vấn LINQ to XML bằng XDocument.</summary>
    public class Bt06Model : AdminPage
    {
        public int Index;
        public string Arg = "";
        public QueryDef Query;
        public DataTable Result;
        public long Ms;

        public void OnGet(int? q, string arg)
        {
            Index = q.HasValue && q.Value >= 1 && q.Value <= FerryQueries.All.Count ? q.Value - 1 : 0;
            Query = FerryQueries.All[Index];
            Arg = arg == null ? (Query.ParamDefault ?? "") : arg.Trim();
            if (Request.Query.ContainsKey("run"))
            {
                try
                {
                    System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                    lock (Repo.XmlLock) Result = Query.Run(Arg);
                    Ms = sw.ElapsedMilliseconds;
                }
                catch (Exception ex) { Err = "Không chạy được truy vấn: " + ex.Message; }
            }
        }
    }
}
