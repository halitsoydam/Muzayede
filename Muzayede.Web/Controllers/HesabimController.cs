using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Muzayede.Web.Data;
using Muzayede.Web.Models;
using Muzayede.Web.Yardimcilar;

namespace Muzayede.Web.Controllers;

/// <summary>
/// Kullanıcı paneli. Buradaki sayfalar yalnızca giriş yapmış kullanıcılara açıktır
/// ve her sorgu "giriş yapan kullanıcının numarası" ile sınırlandırılır.
/// Yani bir kullanıcı başka bir kullanıcının tekliflerini göremez.
/// </summary>
[Authorize]
public class HesabimController : Controller
{
    private readonly MuzayedeContext _db;

    public HesabimController(MuzayedeContext db)
    {
        _db = db;
    }

    /// <summary>Kullanıcının teklif verdiği (katıldığı) açık artırmalar.</summary>
    public async Task<IActionResult> Katildiklarim()
    {
        var kullaniciID = User.KullaniciID();

        if (kullaniciID is null)
        {
            return Challenge();
        }

        var tekliflerim = await _db.Teklifler
            .AsNoTracking()
            .Where(t => t.KullaniciID == kullaniciID.Value)
            .Select(t => new { t.UrunID, t.TeklifTutari })
            .ToListAsync();

        var gruplar = tekliflerim
            .GroupBy(t => t.UrunID)
            .Select(g => new
            {
                UrunID = g.Key,
                EnYuksekTeklifim = g.Max(t => t.TeklifTutari),
                TeklifSayim = g.Count()
            })
            .ToList();

        var urunIDleri = gruplar.Select(g => g.UrunID).ToList();

        var urunler = await _db.Urunler
            .AsNoTracking()
            .Where(u => urunIDleri.Contains(u.UrunID))
            .ToListAsync();

        var liste = gruplar
            .Join(urunler, g => g.UrunID, u => u.UrunID, (g, u) => new KatildigimMuzayede
            {
                Urun = u,
                BenimEnYuksekTeklifim = g.EnYuksekTeklifim,
                TeklifSayim = g.TeklifSayim,
                EnYuksekTeklifBenimMi = u.MevcutEnYuksekTeklif.HasValue
                                        && u.MevcutEnYuksekTeklif.Value == g.EnYuksekTeklifim,
                KazananBenimMi = u.KazananKullaniciID == kullaniciID.Value
            })
            .OrderBy(x => x.Urun.Durum)          // önce devam edenler
            .ThenBy(x => x.Urun.BitisTarihi)
            .ToList();

        return View(liste);
    }

    /// <summary>Kullanıcının tüm teklif geçmişi (en yeni üstte).</summary>
    public async Task<IActionResult> Tekliflerim()
    {
        var kullaniciID = User.KullaniciID();

        if (kullaniciID is null)
        {
            return Challenge();
        }

        var teklifler = await _db.Teklifler
            .AsNoTracking()
            .Include(t => t.Urun)
            .Where(t => t.KullaniciID == kullaniciID.Value)
            .OrderByDescending(t => t.TeklifID)   // en son verilen teklif en üstte
            .ToListAsync();

        return View(teklifler);
    }
}
