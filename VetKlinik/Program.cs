using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);
// Uygulama servislerini ve ayarlarýný (appsettings.json, secrets.json vb.) hazýrlayan yapýlandýrýcýyý baþlatýr.

// MVC Controller, API Controller ve View (Razor sayfalarý) yapýsýný projeye dahil eder.
builder.Services.AddControllersWithViews();

// Servisler ve MCP araçlarý içinden o anki HTTP isteðine ve kullanýcý oturum bilgilerine eriþim saðlar.
builder.Services.AddHttpContextAccessor();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
// secrets.json veya appsettings.json içindeki "DefaultConnection" (PostgreSQL baðlantý adresi) bilgisini okur.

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
    options.Password.RequiredLength = 3; // Ödevdeki 'sau' þifresinin kabul edilmesi için 3 yapýldý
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

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await SeedData.InitializeAsync(scope.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// REST API attribute routing uç noktalarýný (/api/vetklinik/...) etkinleþtirir.
app.MapControllers();

// Varsayýlan MVC rota kuralý
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// MCP Sunucu Uç Noktasý
app.MapMcp("/mcp");

app.Run();
