using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace SongXanhFerry.Core
{
    /// <summary>Liệt kê địa chỉ IP của máy chủ trong mạng LAN để gửi cho máy khác truy cập.</summary>
    public static class LanInfo
    {
        /// <summary>Các địa chỉ IPv4 đang dùng (bỏ loopback, bỏ 169.254.x.x, ưu tiên 192.168 / 10 / 172.16-31).</summary>
        public static List<string> Addresses()
        {
            List<string> list = new List<string>();
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback || ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    foreach (UnicastIPAddressInformation u in ni.GetIPProperties().UnicastAddresses)
                    {
                        if (u.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        if (IPAddress.IsLoopback(u.Address)) continue;
                        string s = u.Address.ToString();
                        if (s.StartsWith("169.254.")) continue;
                        if (!list.Contains(s)) list.Add(s);
                    }
                }
            }
            catch { }
            return list.OrderBy(Rank).ThenBy(x => x).ToList();
        }

        static int Rank(string ip)
        {
            if (ip.StartsWith("192.168.")) return 0;
            if (ip.StartsWith("10.")) return 1;
            if (ip.StartsWith("172.")) return 2;
            return 3;
        }

        /// <summary>Địa chỉ website dạng http://IP:cổng cho từng IP của máy chủ.</summary>
        public static List<string> Urls(int port)
        {
            return Addresses().Select(ip => "http://" + ip + (port == 80 ? "" : ":" + port)).ToList();
        }

        /// <summary>Máy đang gọi có phải chính máy chủ không (localhost).</summary>
        public static bool IsLocal(HttpContext ctx)
        {
            IPAddress r = ctx.Connection.RemoteIpAddress;
            return r == null || IPAddress.IsLoopback(r) || (ctx.Connection.LocalIpAddress != null && r.Equals(ctx.Connection.LocalIpAddress));
        }
    }
}
