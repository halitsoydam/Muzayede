using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Muzayede.Web.Data;
using Muzayede.Web.Models;
using Muzayede.Web.Servisler;
using Muzayede.Web.Yardimcilar;

namespace Muzayede.Web.Controllers;

/// <summary>
/// Yönetici paneli. Sınıfın üzerindeki [Authorize(Roles = "Yonetici")] özniteliği
/// sayesinde buradaki hiçbir sayfaya normal kullanıcı erişemez.
/// Rol kontrolü sunucu tarafında, giriş çerezindeki rolle yapılır; istemciden
/// gönderilen bir değere güvenilmez.
/// </summary>
[Authorize(Roles = "Yonetici")]
public class YoneticiController : Controller
{
    private readonly MuzayedeContext _db;
    private readonly MuzayedeServisi _muzayedeServisi;

    public YoneticiController(MuzayedeContext db, MuzayedeServisi muzayedeServisi)
    {
        _db = db;
        _muzayedeServisi = muzayedeServisi;
    }

    /// <summary>Yönetici ana sayfası: özet bilgiler ve ürün listesi.</summary>
    public async Task<IActionResult> Index()
    {
        var simdi = DateTime.Now;

        var urunler = await _db.Urunler
            .AsNoTracking()
            .OrderBy(u => u.Durum)
            .ThenBy(u => u.BitisTarihi)
            .Select(u => new MuzayedeListesiSatiri
            {
                Urun = u,
                TeklifSayisi = u.Teklifler.Count
            })
            .ToListAsync();

        ViewBag.AktifSayisi = urunler.Count(x => x.Urun.Durum == UrunDurumu.Aktif && x.Urun.BitisTarihi > simdi);
        ViewBag.SuresiDolanSayisi = urunler.Count(x => x.Urun.Durum == UrunDurumu.Aktif && x.Urun.BitisTarihi <= simdi);
        ViewBag.KapaliSayisi = urunler.Count(x => x.Urun.Durum == UrunDurumu.Kapandi);
        ViewBag.KullaniciSayisi = await _db.Kullanicilar.CountAsync();
        ViewBag.TeklifSayisi = await _db.Teklifler.CountAsync();

        return View(urunler);
    }

    // -----------------------------------------------------------------
    // YENİ ÜRÜN EKLEME
    // -----------------------------------------------------------------

    [HttpGet]
    public IActionResult UrunEkle()
    {
        return View(new UrunFormu
        {
            BaslangicTarihi = DateTime.Now,
            BitisTarihi = DateTime.Now.AddDays(7)
        });
    }

    [HttpPost]
    public async Task<IActionResult> UrunEkle(UrunFormu formu)
    {
        if (!ModelState.IsValid)
        {
            return View(formu);
        }

        var urun = new Urun
        {
            UrunAdi = formu.UrunAdi.Trim(),
            Aciklama = string.IsNullOrWhiteSpace(formu.Aciklama) ? null : formu.Aciklama.Trim(),
            BaslangicFiyati = formu.BaslangicFiyati,
            BaslangicTarihi = formu.BaslangicTarihi,
            BitisTarihi = formu.BitisTarihi,
            Durum = UrunDurumu.Aktif
        };

        _db.Urunler.Add(urun);
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"\"{urun.UrunAdi}\" açık artırmaya eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // -----------------------------------------------------------------
    // ÜRÜN DÜZENLEME
    // -----------------------------------------------------------------

    [HttpGet]
    public async Task<IActionResult> UrunDuzenle(int id)
    {
        var urun = await _db.Urunler.AsNoTracking().FirstOrDefaultAsync(u => u.UrunID == id);

        if (urun is null)
        {
            TempData["Hata"] = "Düzenlenmek istenen ürün bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        return View(new UrunFormu
        {
            UrunID = urun.UrunID,
            UrunAdi = urun.UrunAdi,
            Aciklama = urun.Aciklama,
            BaslangicFiyati = urun.BaslangicFiyati,
            BaslangicTarihi = urun.BaslangicTarihi,
            BitisTarihi = urun.BitisTarihi,
            MevcutEnYuksekTeklif = urun.MevcutEnYuksekTeklif
        });
    }

    [HttpPost]
    public async Task<IActionResult> UrunDuzenle(UrunFormu formu)
    {
        var urun = await _db.Urunler.FirstOrDefaultAsync(u => u.UrunID == formu.UrunID);

        if (urun is null)
        {
            TempData["Hata"] = "Düzenlenmek istenen ürün bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        // Doğrulama sırasında ürünün gerçek en yüksek teklifi kullanılsın.
        formu.MevcutEnYuksekTeklif = urun.MevcutEnYuksekTeklif;

        if (!ModelState.IsValid)
        {
            return View(formu);
        }

        urun.UrunAdi = formu.UrunAdi.Trim();
        urun.Aciklama = string.IsNullOrWhiteSpace(formu.Aciklama) ? null : formu.Aciklama.Trim();
        urun.BaslangicFiyati = formu.BaslangicFiyati;
        urun.BaslangicTarihi = formu.BaslangicTarihi;
        urun.BitisTarihi = formu.BitisTarihi;

        await _db.SaveChangesAsync();

        TempData["Basari"] = $"\"{urun.UrunAdi}\" güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // -----------------------------------------------------------------
    // TEKLİF GEÇMİŞİ
    // -----------------------------------------------------------------

    /// <summary>Bir ürünün tüm teklif geçmişini gösterir (yönetici her şeyi görebilir).</summary>
    public async Task<IActionResult> Teklifler(int id)
    {
        var urun = await _db.Urunler
            .AsNoTracking()
            .Include(u => u.KazananKullanici)
            .FirstOrDefaultAsync(u => u.UrunID == id);

        if (urun is null)
        {
            TempData["Hata"] = "Ürün bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        var teklifler = await _db.Teklifler
            .AsNoTracking()
            .Include(t => t.Kullanici)
            .Where(t => t.UrunID == id)
            .OrderByDescending(t => t.TeklifID)
            .ToListAsync();

        ViewBag.Urun = urun;
        return View(teklifler);
    }

    // -----------------------------------------------------------------
    // AÇIK ARTIRMAYI KAPATMA
    // -----------------------------------------------------------------

    /// <summary>
    /// Açık artırmayı kapatır ve kazananı belirler.
    /// (Süresi dolan ürünler ayrıca arka plan servisi tarafından otomatik kapatılır.)
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Kapat(int id)
    {
        var kapandi = await _muzayedeServisi.KapatAsync(id);

        TempData[kapandi ? "Basari" : "Hata"] = kapandi
            ? "Açık artırma kapatıldı ve kazanan belirlendi."
            : "Açık artırma kapatılamadı. Ürün bulunamadı veya zaten kapanmış olabilir.";

        return RedirectToAction(nameof(Index));
    }

    // -----------------------------------------------------------------
    // AÇIK ARTIRMA SONUÇLARI
    // -----------------------------------------------------------------

    /// <summary>Kapanan açık artırmalar: kazanan kullanıcı ve son teklif tutarı.</summary>
    public async Task<IActionResult> Sonuclar()
    {
        var urunler = await _db.Urunler
            .AsNoTracking()
            .Include(u => u.KazananKullanici)
            .Where(u => u.Durum == UrunDurumu.Kapandi)
            .OrderByDescending(u => u.BitisTarihi)
            .ToListAsync();

        return View(urunler);
    }

    // -----------------------------------------------------------------
    // ÜRÜN SİLME
    // -----------------------------------------------------------------

    /// <summary>Silme onay sayfası.</summary>
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var urun = await _db.Urunler
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UrunID == id);

        if (urun is null)
        {
            TempData["Hata"] = "Silinmek istenen ürün bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        return View(urun);
    }

    /// <summary>Ürünü siler. Ürüne ait teklifler de veritabanından silinir (ON DELETE CASCADE).</summary>
    [HttpPost]
    public async Task<IActionResult> SilOnayla(int id)
    {
        var urun = await _db.Urunler.FirstOrDefaultAsync(u => u.UrunID == id);

        if (urun is null)
        {
            TempData["Hata"] = "Silinmek istenen ürün bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        var ad = urun.UrunAdi;

        try
        {
            _db.Urunler.Remove(urun);
            await _db.SaveChangesAsync();
            TempData["Basari"] = $"\"{ad}\" ürünü silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["Hata"] = "Ürün silinemedi. Ürüne bağlı kayıtlar bulunuyor olabilir.";
        }

        return RedirectToAction(nameof(Index));
    }
}
