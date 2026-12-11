using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);
// Uygulama servislerini ve ayarlarýný (appsettings.json, secrets.json vb.) hazýrlayan yapýlandýrýcýyý baþlatýr.

// Add services to the container.
builder.Services.AddControllersWithViews();
// MVC Controller ve View (Razor sayfalarý) yapýsýný projeye dahil eder.

builder.Services.AddHttpContextAccessor();
// Servisler içinden o anki HTTP isteðine ve kullanýcý oturum bilgilerine eriþim saðlar.
builder.Services.AddAuthentication("Cookies")
    .AddCookie("Cookies", options =>
    {
        // Giriþ yapýlmamýþ kullanýcýlarýn yönlendirileceði sayfa yoludur.
        options.LoginPath = "/Account/Login";
        // Yetkisiz eriþimlerde yönlendirilecek sayfa yoludur.
        options.AccessDeniedPath = "/Account/AccessDenied";
    });
// Çerez tabanlý kimlik doðrulama þemasýný kaydeder; korumalý sayfalara girildiðinde hatasýz yönlendirme saðlar.

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
// secrets.json veya appsettings.json içindeki "DefaultConnection" (PostgreSQL baðlantý adresi, veritabaný ve þifre) bilgisini okur.

builder.Services.AddDbContext<VetKlinikDbContext>(options =>
    options.UseNpgsql(connectionString));
// VetKlinikDbContext'i projeye kaydeder ve veritabaný motoru olarak PostgreSQL (Npgsql) kullanacaðýný belirler.

// ASP.NET Core Identity (Kullanýcý ve Rol Yönetimi) Yapýlandýrmasý
builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;
})
.AddEntityFrameworkStores<VetKlinikDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// Ýþ Mantýðý (Service) Katmaný Kayýtlarý
builder.Services.AddScoped<IEvcilHayvanService, EvcilHayvanService>();
builder.Services.AddScoped<IAsiKaydiService, AsiKaydiService>();
builder.Services.AddScoped<IRandevuService, RandevuService>();

// MCP (Model Context Protocol) Sunucu Yapýlandýrmasý
builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();
// MCP sunucusunu HTTP taþýma katmanýyla baþlatýr ve projedeki araçlarý otomatik bulup kaydeder.

var app = builder.Build();
// Yapýlandýrýlan servislerle çalýþtýrýlabilir web uygulamasýný oluþturur.
using (var scope = app.Services.CreateScope())
{
    await SeedData.InitializeAsync(scope.ServiceProvider);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // Geliþtirme (Development) ortamý dýþýndayken beklenmeyen hatalarý /Home/Error sayfasýna yönlendirir.

    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
    // Tarayýcýlarýn siteye güvenli HTTPS üzerinden baðlanmasýný zorunlu kýlan HSTS baþlýðýný ekler.
}

app.UseHttpsRedirection();
// Gelen HTTP isteklerini otomatik olarak HTTPS'e yönlendirir.

app.UseRouting();
// Gelen URL isteklerinin hangi Controller ve Action'a gideceðini eþleþtirme aþamasýný baþlatýr.

app.UseAuthentication();
// Kullanýcýnýn oturum açýp açmadýðýný (kimliðini) doðrular.

app.UseAuthorization();
// Kullanýcýnýn o sayfaya veya kaynaða eriþim yetkisi olup olmadýðýný denetler.

app.MapStaticAssets();
// wwwroot içindeki CSS, JS ve görsel gibi statik dosyalarýn sunulmasýný saðlar.

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();
// Varsayýlan rota kuralýný belirler: adres boþsa HomeController içindeki Index metodunu çalýþtýrýr.

// MCP Sunucu Uç Noktasý
app.MapMcp("/mcp");
// MCP istemcilerinin baðlanacaðý "/mcp" adresini (endpoint) yayýna alýr.

app.Run();
// Web uygulamasýný baþlatýr ve gelen istekleri dinlemeye koyulur.