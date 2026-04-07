using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SV22T1020479.Shop.Data;

var builder = WebApplication.CreateBuilder(args);

// 1. Cau hinh Ket noi SQL Server
builder.Services.AddDbContext<ShopDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. Dang ky dich vu Authentication dung Cookie (Theo yeu cau cua thay)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "SV22T1020479.Auth";
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.Cookie.HttpOnly = true; // Bao mat: ngan chan Javascript truy cap Cookie
        options.Cookie.IsEssential = true; // Bat buoc phai co Cookie de chay app
    });

// 3. Dang ky dich vu Session (Dung de lam Gio hang)
builder.Services.AddHttpContextAccessor();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddControllersWithViews();

var app = builder.Build();

// Cau hinh Pipeline xu ly HTTP
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// 4. THU TU MIDDLEWARE (RAT QUAN TRONG)
app.UseSession();        // Chay Session truoc
app.UseAuthentication(); // Xac thuc danh tinh (Cookie)
app.UseAuthorization();  // Phan quyen

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();