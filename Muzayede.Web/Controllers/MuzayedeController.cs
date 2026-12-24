using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Muzayede.Web.Data;
using Muzayede.Web.Models;
using Muzayede.Web.Servisler;
using Muzayede.Web.Yardimcilar;

namespace Muzayede.Web.Controllers;

/// <summary>
/// Kullanıcı tarafı: açık artırma ürünlerini listeler, ürün detayını gösterir
/// ve teklif verme isteğini <see cref="TeklifServisi"/>'ne gönderir.
///
/// Not: Teklif doğrulaması bu sınıfta değil, servis içinde ve veritabanı
/// işlemi içinde yapılır. Controller yalnızca sonucu ekrana taşır.
/// </summary>
public class MuzayedeController : Controller
{
    private readonly MuzayedeContext _db;
    private readonly TeklifServisi _teklifServisi;

    public MuzayedeController(MuzayedeContext db, TeklifServisi teklifServisi)
    {
        _db = db;
        _teklifServisi = teklifServisi;
    }

    /// <summary>Açık artırma ürünleri listesi (devam eden müzayedeler).</summary>
    public async Task<IActionResult> Index()
    {
        var simdi = DateTime.Now;

        var urunler = await _db.Urunler
            .AsNoTracking()
            .Where(u => u.Durum == UrunDurumu.Aktif && u.BitisTarihi > simdi)
            .OrderBy(u => u.BitisTarihi)
            .Select(u => new MuzayedeListesiSatiri
            {
                Urun = u,
                TeklifSayisi = u.Teklifler.Count
            })
            .ToListAsync();

        return View(urunler);
    }

    /// <summary>Ürün detayları ve teklif verme formu.</summary>
    public async Task<IActionResult> Detay(int id)
    {
        var urun = await _db.Urunler
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UrunID == id);

        if (urun is null)
        {
            return NotFound();
        }

        var teklifSayisi = await _db.Teklifler.CountAsync(t => t.UrunID == id);

        // Yalnızca giriş yapan kullanıcının kendi teklifleri gösterilir.
        var kendiTekliflerim = new List<Teklif>();
        var kullaniciID = User.KullaniciID();

        if (kullaniciID.HasValue)
        {
            kendiTekliflerim = await _db.Teklifler
                .AsNoTracking()
                .Where(t => t.UrunID == id && t.KullaniciID == kullaniciID.Value)
                .OrderByDescending(t => t.TeklifID)
                .ToListAsync();
        }

        var model = new UrunDetay
        {
            Urun = urun,
            TeklifSayisi = teklifSayisi,
            KendiTekliflerim = kendiTekliflerim,
            // Formda önerilen en küçük tutar: güncel fiyat + 1 kuruş
            OnerilenTeklif = urun.GuncelFiyat + 0.01m
        };

        return View(model);
    }

    /// <summary>Teklif verme isteği. Giriş yapmayan kullanıcı giriş sayfasına yönlendirilir.</summary>
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> TeklifVer(TeklifFormu formu)
    {
        if (!ModelState.IsValid)
        {
            var hatalar = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(h => h.ErrorMessage);

            TempData["Hata"] = string.Join(" ", hatalar);
            return RedirectToAction(nameof(Detay), new { id = formu.UrunID });
        }

        var kullaniciID = User.KullaniciID();

        if (kullaniciID is null)
        {
            TempData["Hata"] = "Teklif vermek için giriş yapmalısınız.";
            return RedirectToAction("Giris", "Hesap");
        }

        var sonuc = await _teklifServisi.TeklifVerAsync(formu.UrunID, kullaniciID.Value, formu.Tutar);

        if (sonuc.Basarili)
        {
            TempData["Basari"] = $"Teklifiniz kabul edildi: {Bicimlendirme.Fiyat(sonuc.TeklifTutari)}";
        }
        else
        {
            TempData["Hata"] = sonuc.Hata;
        }

        return RedirectToAction(nameof(Detay), new { id = formu.UrunID });
    }
}
