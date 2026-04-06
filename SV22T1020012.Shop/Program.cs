using Microsoft.AspNetCore.Authentication.Cookies;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

// 1. Thêm các dịch vụ vào container
builder.Services.AddHttpContextAccessor();
builder.Services.AddControllersWithViews()
    .AddMvcOptions(option =>
    {
        // Bỏ qua kiểm tra Nullable mặc định để tránh lỗi Validation không mong muốn trên View
        option.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    });

// 2. Cấu hình Authentication cho Khách hàng (Nếu có chức năng đăng nhập khách hàng)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(option =>
    {
        option.Cookie.Name = "SV22T1020012.Shop.Auth"; // Tên cookie riêng cho bản Shop
        option.LoginPath = "/Account/Login";
        option.AccessDeniedPath = "/Account/AccessDenied";
        option.ExpireTimeSpan = TimeSpan.FromMinutes(10); // Sau 10 phút tự động Logout
        option.SlidingExpiration = false;
    });

// 3. Cấu hình Session (Quan trọng để làm Giỏ hàng)
builder.Services.AddSession(option =>
{
    option.IdleTimeout = TimeSpan.FromMinutes(60); // Session giỏ hàng thường để 60p
    option.Cookie.Name = "SV22T1020012.Shop.Session";
    option.Cookie.HttpOnly = true;
    option.Cookie.IsEssential = true;
});

var app = builder.Build();

// 4. Cấu hình HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseSession(); // Đảm bảo gọi sau UseRouting và trước MapControllerRoute

// 5. Cấu hình định dạng ngôn ngữ/tiền tệ (vi-VN cho VNĐ)
var cultureInfo = new CultureInfo("vi-VN");
CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;

// 6. Cấu hình định tuyến (Routing)
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// 7. Khởi tạo chuỗi kết nối cho Business Layer
// LƯU Ý: Đảm bảo trong appsettings.json của dự án Shop có mục "LiteCommerceDB"
string connectionString = app.Configuration.GetConnectionString("LiteCommerceDB")
    ?? throw new InvalidOperationException("ConnectionString 'LiteCommerceDB' không tìm thấy trong appsettings.json.");

SV22T1020012.BusinessLayers.Configuration.Initialize(connectionString);

app.Run();