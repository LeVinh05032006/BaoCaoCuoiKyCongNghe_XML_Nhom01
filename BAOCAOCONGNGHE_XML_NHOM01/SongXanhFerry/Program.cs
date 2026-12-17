using SongXanhFerry.Core;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages(o =>
{
    // Toàn bộ khu quản trị cần đăng nhập, riêng trang đăng nhập thì công khai
    o.Conventions.AuthorizeFolder("/Admin");
    o.Conventions.AllowAnonymousToPage("/Admin/DangNhap");
});
builder.Services.AddAuthentication(AdminAuth.Scheme).AddCookie(AdminAuth.Scheme, o =>
{
    o.LoginPath = "/Admin/DangNhap";
    o.AccessDeniedPath = "/Admin/DangNhap";
    o.Cookie.Name = "SXF.Admin";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.ExpireTimeSpan = TimeSpan.FromHours(2);
    o.SlidingExpiration = true;
});
builder.Services.AddAuthorization();

// Đường dẫn thư mục Data (XML, XSLT, SQL) và cấu hình kết nối đã lưu
AppConfig.Init(builder.Environment.ContentRootPath);
AppConfig.Load();

var app = builder.Build();

// Mọi lỗi không lường trước đều hiện trang thông báo thân thiện thay vì làm sập website
app.UseExceptionHandler("/Loi");
app.UseStatusCodePagesWithReExecute("/Loi", "?code={0}");
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();

// Khi chạy với --urls http://0.0.0.0:PORT, in ra địa chỉ để gửi cho các máy khác trong mạng LAN
app.Lifetime.ApplicationStarted.Register(() =>
{
    try
    {
        var addrs = app.Urls.ToList();
        int port = 0;
        bool all = false;
        foreach (string a in addrs)
        {
            Uri u;
            if (!Uri.TryCreate(a.Replace("0.0.0.0", "localhost").Replace("[::]", "localhost").Replace("://*", "://localhost").Replace("://+", "://localhost"), UriKind.Absolute, out u)) continue;
            port = u.Port;
            if (a.Contains("0.0.0.0") || a.Contains("[::]") || a.Contains("://*") || a.Contains("://+")) all = true;
        }
        Console.WriteLine();
        Console.WriteLine("=== SONG XANH FERRY ===");
        Console.WriteLine("Tren may chu    : http://localhost:" + port);
        if (all)
        {
            Console.WriteLine("Cac may khac (cung mang LAN/Wi-Fi) mo trinh duyet va nhap mot trong cac dia chi:");
            foreach (string u in LanInfo.Urls(port)) Console.WriteLine("   " + u);
            Console.WriteLine("Khu quan tri    : them /Admin vao sau dia chi (can dang nhap)");
        }
        else Console.WriteLine("(Chi truy cap duoc tren may nay. Muon cho may khac vao: dotnet run --urls \"http://0.0.0.0:" + port + "\")");
        Console.WriteLine();
    }
    catch { }
});

app.Run();
