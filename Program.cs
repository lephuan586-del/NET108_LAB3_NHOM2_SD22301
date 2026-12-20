using Microsoft.AspNetCore.Authentication.Cookies;
using NET108_LAB3_NHOM2_SD22301.DAL;
using NET108_LAB3_NHOM2_SD22301.Utils;

var builder = WebApplication.CreateBuilder(args);

// Gán chuỗi kết nối cho lớp tiện ích DBUtil
DBUtil.connString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "";

// Tự động bổ sung các cột hỗ trợ khôi phục ẩn danh cho bảng members nếu DB chưa chạy script
try
{
    MemberDAL.EnsureAnonymizeColumns();
}
catch (Exception ex)
{
    Console.Error.WriteLine($"[Startup] Không thể tự động cập nhật cột ẩn danh cho bảng members ({ex.GetType().Name}: {ex.Message}) - hãy chạy Scripts/AddMemberAnonymizeBackup.sql.");
}

builder.Services.AddControllersWithViews(options =>
{
    var p = options.ModelBindingMessageProvider;
    p.SetValueMustNotBeNullAccessor(_ => "Trường này không được để trống.");
    p.SetValueIsInvalidAccessor(val => $"Giá trị '{val}' không hợp lệ.");
    p.SetAttemptedValueIsInvalidAccessor((val, field) => $"Giá trị '{val}' không hợp lệ cho {field}.");
    p.SetMissingBindRequiredValueAccessor(field => $"Vui lòng nhập {field}.");
    p.SetMissingKeyOrValueAccessor(() => "Vui lòng nhập giá trị.");
});
builder.Services.AddMemoryCache();

// Đăng ký các lớp DAL
builder.Services.AddTransient<UserDAL>();
builder.Services.AddTransient<CategoryDAL>();
builder.Services.AddTransient<DrinkDAL>();
builder.Services.AddTransient<CardDAL>();
builder.Services.AddTransient<BillDAL>();
builder.Services.AddTransient<BillDetailDAL>();
builder.Services.AddTransient<MemberDAL>();

// Xác thực bằng Cookie
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login/Login";
        options.AccessDeniedPath = "/Home/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(24);
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("EmployeeOrManager", p => p.RequireRole("Employee", "Manager"));
    options.AddPolicy("EmployeeOnly", p => p.RequireRole("Employee"));
    options.AddPolicy("ManagerOnly", p => p.RequireRole("Manager"));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Trang lỗi thân thiện cho mọi status 400-599 (404, 403...): re-execute về /Home/Error?code={0}
app.UseStatusCodePagesWithReExecute("/Home/Error", "?code={0}");

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// Seed tài khoản mặc định nếu bảng users trống
try
{
    if (DBUtil.executeScalar("SELECT COUNT(*) FROM users", null) is 0)
    {
        DBUtil.executeNonQuery(
            "INSERT INTO users (email, password, full_name, phone, role, active) VALUES (@1,@2,@3,@4,@5,@6)",
            new List<object> { "manager@domixi.com", BCrypt.Net.BCrypt.HashPassword("Manager@123"), "Quản lý DoMixi", "0900000001", true, true });
        DBUtil.executeNonQuery(
            "INSERT INTO users (email, password, full_name, phone, role, active) VALUES (@1,@2,@3,@4,@5,@6)",
            new List<object> { "staff@domixi.com", BCrypt.Net.BCrypt.HashPassword("Staff@123"), "Nhân viên DoMixi", "0900000002", false, true });
    }
}
catch { /* bỏ qua nếu chưa có DB */ }

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Login}/{action=Login}/{id?}");

app.Run();
