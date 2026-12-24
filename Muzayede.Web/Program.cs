using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Muzayede.Web.Data;
using Muzayede.Web.Models;
using Muzayede.Web.Servisler;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------
// 1) Kültür ayarı
//    Formdan gelen sayılar HTML standartına uygun olarak "1234.50" biçiminde
//    gönderilir. Bu yüzden ayrıştırma işlemleri için sabit (Invariant) kültür
//    kullanıyoruz. Ekranda Türkçe biçim göstermek için Yardimcilar/Bicimlendirme.cs
//    sınıfı kullanılır ("1.234,50 TL").
// ---------------------------------------------------------------------
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

// ---------------------------------------------------------------------
// 2) Veritabanı
//    Varsayılan sağlayıcı SQL Server'dır. SQL Server kurulmadan hızlıca
//    denemek isteyenler appsettings.json içinde "Saglayici": "Sqlite"
//    yazabilir (bu modda örnek veriler otomatik oluşturulur).
// ---------------------------------------------------------------------
var saglayici = builder.Configuration["Veritabani:Saglayici"] ?? "SqlServer";
var baglantiDizesi = builder.Configuration.GetConnectionString("MuzayedeBaglantisi");

builder.Services.AddDbContext<MuzayedeContext>(secenekler =>
{
    if (saglayici.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
    {
        secenekler.UseSqlite(baglantiDizesi);
    }
    else
    {
        secenekler.UseSqlServer(baglantiDizesi);
    }
});

// ---------------------------------------------------------------------
// 3) Uygulama servisleri
// ---------------------------------------------------------------------
builder.Services.AddScoped<IPasswordHasher<Kullanici>, PasswordHasher<Kullanici>>();
builder.Services.AddScoped<TeklifServisi>();
builder.Services.AddScoped<MuzayedeServisi>();

// Süresi dolan açık artırmaları arka planda otomatik kapatır.
builder.Services.AddHostedService<OtomatikKapatmaIsi>();

// ---------------------------------------------------------------------
// 4) Giriş sistemi (cookie tabanlı kimlik doğrulama)
// ---------------------------------------------------------------------
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(secenekler =>
    {
        secenekler.Cookie.Name = "MuzayedeCerez";
        secenekler.LoginPath = "/Hesap/Giris";          // giriş yapmamış kullanıcı buraya gider
        secenekler.AccessDeniedPath = "/Hesap/Yetkisiz"; // yetkisi olmayan kullanıcı buraya gider
        secenekler.ExpireTimeSpan = TimeSpan.FromHours(3);
        secenekler.SlidingExpiration = true;
    });

// ---------------------------------------------------------------------
// 5) MVC + CSRF koruması
//    AutoValidateAntiforgeryToken: TÜM POST isteklerinde gizli doğrulama
//    anahtarını (antiforgery token) zorunlu kılar.
// ---------------------------------------------------------------------
builder.Services
    .AddControllersWithViews(secenekler =>
    {
        secenekler.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    });

var app = builder.Build();

// ---------------------------------------------------------------------
// 6) Veritabanı hazırlığı
// ---------------------------------------------------------------------
using (var kapsam = app.Services.CreateScope())
{
    var db = kapsam.ServiceProvider.GetRequiredService<MuzayedeContext>();
    var gunluk = kapsam.ServiceProvider.GetRequiredService<ILogger<Program>>();

    if (db.Database.IsSqlite())
    {
        // Deneme modu: tabloları oluştur ve örnek verileri ekle.
        await db.Database.EnsureCreatedAsync();

        var hashleyici = kapsam.ServiceProvider.GetRequiredService<IPasswordHasher<Kullanici>>();
        await VeriTohumu.TohumlaAsync(db, hashleyici);
    }
    else
    {
        // SQL Server: tablolar SSMS'te çalıştırılan betik ile oluşturulmalıdır.
        if (!await db.Database.CanConnectAsync())
        {
            gunluk.LogError(
                "SQL Server veritabanına bağlanılamadı. " +
                "1) SQL Server hizmetinin çalıştığından emin olun. " +
                "2) SSMS'te Veritabani/MuzayedeDB.sql betiğini çalıştırın. " +
                "3) appsettings.json içindeki MuzayedeBaglantisi bağlantı dizesini kontrol edin.");
        }
    }
}

// ---------------------------------------------------------------------
// 7) HTTP istek hattı (middleware sırası önemlidir)
// ---------------------------------------------------------------------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Hata");
}

app.UseStatusCodePagesWithReExecute("/Home/Hata", "?kod={0}");
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();   // önce "kim bu kullanıcı?" sorusu
app.UseAuthorization();    // sonra "bu işlemi yapabilir mi?" sorusu

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

/// <summary>
/// Test projesinin uygulamayı başlatabilmesi için işaretlenmiş sınıf.
/// (Program.cs dosyası üst düzey ifadelerden oluştuğu için gereklidir.)
/// </summary>
public partial class Program
{
}
