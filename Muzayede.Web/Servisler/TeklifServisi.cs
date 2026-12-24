using System.Data;
using Microsoft.EntityFrameworkCore;
using Muzayede.Web.Data;
using Muzayede.Web.Models;
using Muzayede.Web.Yardimcilar;

namespace Muzayede.Web.Servisler;

/// <summary>
/// Projenin en önemli sınıfı: teklif doğrulama kuralını uygular.
///
/// KURAL: Yeni teklif, mevcut en yüksek tekliften KESİNLİKLE büyük olmalıdır.
///        Hiç teklif yoksa başlangıç fiyatından büyük olmalıdır.
///
/// Bu kontrol yalnızca arayüzde değil, burada (sunucu tarafında) ve
/// veritabanı işlemi içinde yapılır:
///   1) İşlem (transaction) SERIALIZABLE seviyesinde başlatılır.
///   2) Ürün satırı SQL Server'da "WITH (UPDLOCK, HOLDLOCK)" ile kilitlenerek okunur.
///   3) Kontrolden sonra teklif eklenir ve ürünün güncel fiyatı güncellenir.
///   4) Hepsi başarılıysa işlem onaylanır; hata olursa geri alınır.
///
/// Böylece iki kullanıcı aynı anda teklif verse bile ikinci istek birincinin
/// bitmesini bekler ve ESKİ (bayat) fiyat üzerinden teklif kabul edilmez.
/// </summary>
public class TeklifServisi
{
    /// <summary>Kabul edilen en büyük teklif tutarı (yanlış girişlere karşı üst sınır).</summary>
    public const decimal EnBuyukTeklifTutari = 100_000_000m;

    private readonly MuzayedeContext _db;
    private readonly ILogger<TeklifServisi> _gunluk;

    public TeklifServisi(MuzayedeContext db, ILogger<TeklifServisi> gunluk)
    {
        _db = db;
        _gunluk = gunluk;
    }

    /// <summary>
    /// Verilen ürüne teklif verir. Teklif geçersizse veritabanına hiçbir şey yazılmaz
    /// ve Türkçe hata mesajı döner.
    /// </summary>
    /// <param name="urunID">Teklif verilecek ürünün numarası.</param>
    /// <param name="kullaniciID">Teklifi veren kullanıcının numarası (sunucudan gelir).</param>
    /// <param name="tutar">Teklif edilen tutar.</param>
    public async Task<TeklifSonucu> TeklifVerAsync(int urunID, int kullaniciID, decimal tutar)
    {
        // --- 1. Veritabanına gitmeden yapılabilecek kontroller ---
        if (tutar <= 0)
        {
            return TeklifSonucu.Basarisiz("Teklif tutarı sıfırdan büyük olmalıdır.");
        }

        if (tutar > EnBuyukTeklifTutari)
        {
            return TeklifSonucu.Basarisiz(
                $"Teklif tutarı en fazla {Bicimlendirme.Fiyat(EnBuyukTeklifTutari)} olabilir.");
        }

        // --- 2. Kilitleme ve kaydetme: hepsi tek bir işlem (transaction) içinde ---
        await using var islem = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        try
        {
            // Ürün satırı kilitli okunur (SQL Server: UPDLOCK + HOLDLOCK).
            var urun = await _db.Urunler
                .FromSqlRaw(SqlSorgulari.KilitliUrunSorgusu(_db), urunID)
                .SingleOrDefaultAsync();

            if (urun is null)
            {
                return TeklifSonucu.Basarisiz("Böyle bir ürün bulunamadı.");
            }

            if (urun.Durum == UrunDurumu.Kapandi)
            {
                return TeklifSonucu.Basarisiz("Bu açık artırma kapanmıştır. Kapanan ürünlere teklif verilemez.");
            }

            var simdi = DateTime.Now;

            if (urun.BitisTarihi <= simdi)
            {
                return TeklifSonucu.Basarisiz("Açık artırmanın süresi dolmuştur. Süresi biten ürünlere teklif verilemez.");
            }

            // Karşılaştırma ölçüsü: teklif varsa mevcut en yüksek teklif, yoksa başlangıç fiyatı.
            var guncelFiyat = urun.GuncelFiyat;

            // >>> ANA KURAL: yeni teklif güncel fiyattan kesinlikle büyük olmalıdır. <<<
            if (tutar <= guncelFiyat)
            {
                var olcu = urun.TeklifVarMi ? "mevcut en yüksek tekliften" : "başlangıç fiyatından";
                return TeklifSonucu.Basarisiz(
                    $"Teklifiniz kabul edilmedi: yeni teklifiniz {olcu} " +
                    $"({Bicimlendirme.Fiyat(guncelFiyat)}) kesinlikle büyük olmalıdır.");
            }

            // --- 3. Teklifi ekle ve ürünün güncel en yüksek teklifini güncelle ---
            _db.Teklifler.Add(new Teklif
            {
                UrunID = urun.UrunID,
                KullaniciID = kullaniciID,
                TeklifTutari = tutar,
                TeklifTarihi = simdi
            });

            urun.MevcutEnYuksekTeklif = tutar;

            await _db.SaveChangesAsync();

            // --- 4. Her şey yolundaysa işlemi onayla ---
            await islem.CommitAsync();

            _gunluk.LogInformation(
                "Teklif kaydedildi. ÜrünID={UrunID}, KullaniciID={KullaniciID}, Tutar={Tutar}",
                urunID, kullaniciID, tutar);

            return TeklifSonucu.Basari(tutar);
        }
        catch (DbUpdateException ex)
        {
            // Kısıt ihlali: aynı tutarda teklif (benzersiz indeks) veya geçersiz değer.
            await islem.RollbackAsync();
            _gunluk.LogWarning(ex, "Teklif kaydedilemedi (ÜrünID={UrunID}).", urunID);

            return TeklifSonucu.Basarisiz(
                "Teklif kaydedilemedi. Aynı anda aynı tutarda bir teklif verilmiş olabilir. " +
                "Sayfayı yenileyip tekrar deneyin.");
        }
        catch (Exception ex)
        {
            await islem.RollbackAsync();
            _gunluk.LogError(ex, "Teklif verilirken beklenmeyen hata (ÜrünID={UrunID}).", urunID);

            return TeklifSonucu.Basarisiz(
                "Teklif kaydedilirken beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.");
        }
    }
}
