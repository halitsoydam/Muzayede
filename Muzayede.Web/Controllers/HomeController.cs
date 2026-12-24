using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Muzayede.Web.Data;
using Muzayede.Web.Models;

namespace Muzayede.Web.Controllers;

/// <summary>Ana sayfa ve hata sayfasını gösterir.</summary>
public class HomeController : Controller
{
    private readonly MuzayedeContext _db;

    public HomeController(MuzayedeContext db)
    {
        _db = db;
    }

    /// <summary>Ana sayfa: devam eden açık artırmalardan birkaç tanesini gösterir.</summary>
    public async Task<IActionResult> Index()
    {
        var simdi = DateTime.Now;

        var urunler = await _db.Urunler
            .AsNoTracking()
            .Where(u => u.Durum == UrunDurumu.Aktif && u.BitisTarihi > simdi)
            .OrderBy(u => u.BitisTarihi)
            .Take(6)
            .Select(u => new MuzayedeListesiSatiri
            {
                Urun = u,
                TeklifSayisi = u.Teklifler.Count
            })
            .ToListAsync();

        return View(urunler);
    }

    /// <summary>Beklenmeyen hata veya bulunamayan sayfa durumunda gösterilir.</summary>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Hata(int? kod)
    {
        ViewBag.Kod = kod;
        return View();
    }
}
