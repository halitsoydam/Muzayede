using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Muzayede.Web.Data;
using Muzayede.Web.Models;

namespace Muzayede.Web.Controllers;

/// <summary>
/// Kayıt olma, giriş yapma ve çıkış yapma işlemlerini yönetir.
/// Şifreler PBKDF2 (PasswordHasher) ile karma hâline getirilerek saklanır.
/// </summary>
public class HesapController : Controller
{
    private readonly MuzayedeContext _db;
    private readonly IPasswordHasher<Kullanici> _sifreHashleyici;

    public HesapController(MuzayedeContext db, IPasswordHasher<Kullanici> sifreHashleyici)
    {
        _db = db;
        _sifreHashleyici = sifreHashleyici;
    }

    // -----------------------------------------------------------------
    // KAYIT OL
    // -----------------------------------------------------------------

    [HttpGet]
    public IActionResult Kayit()
    {
        return View(new KayitFormu());
    }

    [HttpPost]
    public async Task<IActionResult> Kayit(KayitFormu formu)
    {
        if (!ModelState.IsValid)
        {
            return View(formu);
        }

        var eposta = formu.Eposta.Trim().ToLowerInvariant();
        var kullaniciAdi = formu.KullaniciAdi.Trim();

        // Aynı e-posta veya kullanıcı adı iki kez kullanılamaz.
        if (await _db.Kullanicilar.AnyAsync(k => k.Eposta == eposta))
        {
            ModelState.AddModelError(nameof(KayitFormu.Eposta),
                "Bu e-posta adresi ile daha önce kayıt olunmuş.");
            return View(formu);
        }

        if (await _db.Kullanicilar.AnyAsync(k => k.KullaniciAdi.ToLower() == kullaniciAdi.ToLower()))
        {
            ModelState.AddModelError(nameof(KayitFormu.KullaniciAdi),
                "Bu kullanıcı adı kullanılıyor. Lütfen başka bir ad seçin.");
            return View(formu);
        }

        var yeniKullanici = new Kullanici
        {
            KullaniciAdi = kullaniciAdi,
            Eposta = eposta,
            // DİKKAT: Rol, formdan gelen bir değere göre değil, sunucu tarafında sabit atanır.
            // Böylece kimse kendini yönetici yapamaz. (Yönetici yetkisi SQL betiği ile verilir.)
            Rol = KullaniciRolu.Kullanici
        };

        // Şifreyi karma hâline getirip saklıyoruz (düz metin şifre veritabanına yazılmaz).
        yeniKullanici.SifreHash = _sifreHashleyici.HashPassword(yeniKullanici, formu.Sifre);

        _db.Kullanicilar.Add(yeniKullanici);
        await _db.SaveChangesAsync();

        await GirisYaptirAsync(yeniKullanici, beniHatirla: false);

        TempData["Basari"] = $"Hoş geldiniz {yeniKullanici.KullaniciAdi}! Kaydınız oluşturuldu.";
        return RedirectToAction("Index", "Home");
    }

    // -----------------------------------------------------------------
    // GİRİŞ YAP
    // -----------------------------------------------------------------

    [HttpGet]
    public IActionResult Giris(string? donusUrl)
    {
        ViewBag.DonusUrl = donusUrl;
        return View(new GirisFormu());
    }

    [HttpPost]
    public async Task<IActionResult> Giris(GirisFormu formu, string? donusUrl)
    {
        ViewBag.DonusUrl = donusUrl;

        if (!ModelState.IsValid)
        {
            return View(formu);
        }

        var eposta = formu.Eposta.Trim().ToLowerInvariant();
        var kullanici = await _db.Kullanicilar.FirstOrDefaultAsync(k => k.Eposta == eposta);

        if (kullanici is null)
        {
            // Güvenlik: "bu e-posta yok" demek yerine tek ve genel bir hata mesajı veriyoruz.
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(formu);
        }

        var dogrulamaSonucu = _sifreHashleyici.VerifyHashedPassword(kullanici, kullanici.SifreHash, formu.Sifre);

        if (dogrulamaSonucu == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(formu);
        }

        await GirisYaptirAsync(kullanici, formu.BeniHatirla);

        // Yönlendirme adresi sadece site içi bir adres olabilir (açık yönlendirme açığını önler).
        if (!string.IsNullOrWhiteSpace(donusUrl) && Url.IsLocalUrl(donusUrl))
        {
            return Redirect(donusUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    // -----------------------------------------------------------------
    // ÇIKIŞ YAP
    // -----------------------------------------------------------------

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Cikis()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Basari"] = "Çıkış yapıldı. Tekrar bekleriz.";
        return RedirectToAction("Index", "Home");
    }

    // -----------------------------------------------------------------
    // YETKİSİZ ERİŞİM SAYFASI
    // -----------------------------------------------------------------

    [HttpGet]
    public IActionResult Yetkisiz()
    {
        return View();
    }

    /// <summary>
    /// Kullanıcıyı çerezle (cookie) sisteme giriş yapmış hâle getirir.
    /// Rol bilgisi de burada, sunucu tarafındaki veritabanı değerinden yazılır.
    /// </summary>
    private async Task GirisYaptirAsync(Kullanici kullanici, bool beniHatirla)
    {
        var talepler = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.KullaniciID.ToString()),
            new(ClaimTypes.Name, kullanici.KullaniciAdi),
            new(ClaimTypes.Role, kullanici.Rol.ToString())
        };

        var kimlik = new ClaimsIdentity(talepler, CookieAuthenticationDefaults.AuthenticationScheme);

        var ozellikler = new AuthenticationProperties
        {
            IsPersistent = beniHatirla
        };

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(kimlik),
            ozellikler);
    }
}
