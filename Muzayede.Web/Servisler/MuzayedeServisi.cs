using System.Data;
using Microsoft.EntityFrameworkCore;
using Muzayede.Web.Data;
using Muzayede.Web.Models;

namespace Muzayede.Web.Servisler;

/// <summary>
/// Açık artırmayı kapatma ve kazananı belirleme işlemleri.
/// Hem yönetici panelindeki "Kapat" butonu hem de otomatik kapatma işi bu servisi kullanır.
/// </summary>
public class MuzayedeServisi
{
    private readonly MuzayedeContext _db;
    private readonly ILogger<MuzayedeServisi> _gunluk;

    public MuzayedeServisi(MuzayedeContext db, ILogger<MuzayedeServisi> gunluk)
    {
        _db = db;
        _gunluk = gunluk;
    }

    /// <summary>
    /// Süresi dolmuş ama hâlâ "Aktif" görünen tüm açık artırmaları kapatır.
    /// Kaç açık artırmanın kapatıldığını döner.
    /// </summary>
    public async Task<int> SuresiBitenleriKapatAsync()
    {
        var simdi = DateTime.Now;

        var bitenUrunIDleri = await _db.Urunler
            .Where(u => u.Durum == UrunDurumu.Aktif && u.BitisTarihi <= simdi)
            .OrderBy(u => u.UrunID)
            .Select(u => u.UrunID)
            .ToListAsync();

        var kapatilanSayisi = 0;

        foreach (var urunID in bitenUrunIDleri)
        {
            if (await KapatAsync(urunID))
            {
                kapatilanSayisi++;
            }
        }

        if (kapatilanSayisi > 0)
        {
            _gunluk.LogInformation("{Sayi} açık artırma süresi dolduğu için kapatıldı.", kapatilanSayisi);
        }

        return kapatilanSayisi;
    }

    /// <summary>
    /// Tek bir açık artırmayı kapatır ve kazananı belirler.
    /// Kapanmış bir ürün için tekrar çağrılırsa false döner.
    /// </summary>
    public async Task<bool> KapatAsync(int urunID)
    {
        await using var islem = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        try
        {
            var urun = await _db.Urunler
                .FromSqlRaw(SqlSorgulari.KilitliUrunSorgusu(_db), urunID)
                .SingleOrDefaultAsync();

            if (urun is null || urun.Durum == UrunDurumu.Kapandi)
            {
                await islem.RollbackAsync();
                return false;
            }

            // Teklif tutarları her zaman artan sırada olduğu için
            // en son eklenen teklif (en büyük TeklifID) en yüksek tekliftir.
            var kazananTeklif = await _db.Teklifler
                .Where(t => t.UrunID == urunID)
                .OrderByDescending(t => t.TeklifID)
                .FirstOrDefaultAsync();   // en son verilen teklif = en yüksek teklif

            urun.Durum = UrunDurumu.Kapandi;

            if (kazananTeklif is not null)
            {
                urun.KazananKullaniciID = kazananTeklif.KullaniciID;
                urun.MevcutEnYuksekTeklif = kazananTeklif.TeklifTutari;
            }

            await _db.SaveChangesAsync();
            await islem.CommitAsync();

            _gunluk.LogInformation("Açık artırma kapatıldı. ÜrünID={UrunID}", urunID);
            return true;
        }
        catch (Exception ex)
        {
            await islem.RollbackAsync();
            _gunluk.LogError(ex, "Açık artırma kapatılırken hata oluştu (ÜrünID={UrunID}).", urunID);
            return false;
        }
    }
}
