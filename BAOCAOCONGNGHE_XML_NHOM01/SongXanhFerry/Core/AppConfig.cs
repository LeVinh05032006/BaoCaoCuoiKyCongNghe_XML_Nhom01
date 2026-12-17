using System.Xml.Linq;

namespace SongXanhFerry.Core
{
    /// <summary>Cấu hình kết nối CSDL, nguồn dữ liệu và đường dẫn thư mục dữ liệu.</summary>
    public static class AppConfig
    {
        // ===== SQL Server =====
        public static string SqlServer = @"DESKTOP-L24T2QO\LEVINH";
        public static string SqlDatabase = "VanTaiThuyNoiDia";
        public static bool SqlWindowsAuth = false;     // true: dùng Windows Authentication
        public static string SqlUser = "sa";
        public static string SqlPassword = "123456";

        // ===== MySQL =====
        public static string MySqlHost = "localhost";
        public static int MySqlPort = 3306;
        public static string MySqlDatabase = "vantaithuy_mysql";
        public static string MySqlUser = "root";
        public static string MySqlPassword = "123456";

        /// <summary>Auto: dùng SQL Server nếu kết nối được, ngược lại dùng file XML | Sql: chỉ SQL Server | Xml: chỉ file XML.</summary>
        public static string NguonDuLieu = "Auto";

        static string dataDir = Path.Combine(AppContext.BaseDirectory, "Data");

        /// <summary>Tìm thư mục Data: ưu tiên thư mục của project (chạy bằng F5), nếu không có thì dùng thư mục cạnh file chạy.</summary>
        public static void Init(string contentRoot)
        {
            string a = Path.Combine(contentRoot ?? "", "Data");
            string b = Path.Combine(AppContext.BaseDirectory, "Data");
            dataDir = Directory.Exists(a) ? a : b;
            Directory.CreateDirectory(dataDir);
        }

        public static string DataDir { get { return dataDir; } }
        public static string ExportDir { get { return Path.Combine(DataDir, "Export"); } }
        public static string XsdDir { get { return Path.Combine(DataDir, "Xsd"); } }
        public static string XsltDir { get { return Path.Combine(DataDir, "Xslt"); } }
        public static string SqlDir { get { return Path.Combine(DataDir, "Sql"); } }
        public static string UploadDir { get { return Path.Combine(DataDir, "Upload"); } }
        public static string ConfigFile { get { return Path.Combine(DataDir, "config.xml"); } }

        public static string DataFile(string name) { return Path.Combine(DataDir, name); }
        public static string ExportFile(string name)
        {
            Directory.CreateDirectory(ExportDir);
            return Path.Combine(ExportDir, name);
        }

        /// <summary>Bọc giá trị trong dấu nháy nếu có ký tự đặc biệt (; " ' =) để không làm hỏng chuỗi kết nối.</summary>
        static string Quote(string v)
        {
            v = v ?? "";
            if (v.IndexOfAny(new[] { ';', '"', '\'', '=' }) < 0) return v;
            return "\"" + v.Replace("\"", "\"\"") + "\"";
        }

        public static string SqlConnString(bool master, int timeout = 8)
        {
            string db = master ? "master" : SqlDatabase;
            string cs = "Data Source=" + SqlServer + ";Initial Catalog=" + db + ";";
            if (SqlWindowsAuth) cs += "Integrated Security=True;";
            else cs += "User ID=" + Quote(SqlUser) + ";Password=" + Quote(SqlPassword) + ";";
            cs += "Encrypt=False;TrustServerCertificate=True;Connect Timeout=" + timeout + ";";
            return cs;
        }

        public static string MySqlConnString(bool withDb)
        {
            string cs = "Server=" + MySqlHost + ";Port=" + MySqlPort + ";User ID=" + MySqlUser +
                        ";Password=" + Quote(MySqlPassword) + ";CharSet=utf8mb4;AllowPublicKeyRetrieval=True;ConnectionTimeout=8;";
            if (withDb) cs += "Database=" + MySqlDatabase + ";";
            return cs;
        }

        public static void Load()
        {
            try
            {
                if (!File.Exists(ConfigFile)) return;
                XElement r = XDocument.Load(ConfigFile).Root;
                if (r == null) return;
                SqlServer = (string)r.Element("SqlServer") ?? SqlServer;
                SqlDatabase = (string)r.Element("SqlDatabase") ?? SqlDatabase;
                SqlWindowsAuth = ((string)r.Element("SqlWindowsAuth") ?? "false") == "true";
                SqlUser = (string)r.Element("SqlUser") ?? SqlUser;
                SqlPassword = (string)r.Element("SqlPassword") ?? SqlPassword;
                MySqlHost = (string)r.Element("MySqlHost") ?? MySqlHost;
                int port; if (int.TryParse((string)r.Element("MySqlPort"), out port)) MySqlPort = port;
                MySqlDatabase = (string)r.Element("MySqlDatabase") ?? MySqlDatabase;
                MySqlUser = (string)r.Element("MySqlUser") ?? MySqlUser;
                MySqlPassword = (string)r.Element("MySqlPassword") ?? MySqlPassword;
                string nguon = (string)r.Element("NguonDuLieu");
                if (nguon == "Auto" || nguon == "Sql" || nguon == "Xml") NguonDuLieu = nguon;
            }
            catch { /* file cấu hình hỏng thì dùng giá trị mặc định */ }
        }

        public static void Save()
        {
            Directory.CreateDirectory(DataDir);
            XDocument d = new XDocument(new XDeclaration("1.0", "utf-8", null),
                new XElement("CauHinh",
                    new XElement("SqlServer", SqlServer),
                    new XElement("SqlDatabase", SqlDatabase),
                    new XElement("SqlWindowsAuth", SqlWindowsAuth ? "true" : "false"),
                    new XElement("SqlUser", SqlUser),
                    new XElement("SqlPassword", SqlPassword),
                    new XElement("MySqlHost", MySqlHost),
                    new XElement("MySqlPort", MySqlPort),
                    new XElement("MySqlDatabase", MySqlDatabase),
                    new XElement("MySqlUser", MySqlUser),
                    new XElement("MySqlPassword", MySqlPassword),
                    new XElement("NguonDuLieu", NguonDuLieu)));
            d.Save(ConfigFile);
        }
    }
}
