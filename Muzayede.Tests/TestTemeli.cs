using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Muzayede.Web.Data;
using Muzayede.Web.Models;
using Muzayede.Web.Servisler;

namespace Muzayede.Tests;

/// <summary>
/// Testlerin ortak altyapısı.
///
/// Not: Gerçek proje SQL Server kullanır. Testlerde ise her test için
/// geçici bir SQLite dosya veritabanı oluşturulur; böylece SQL Server
/// kurmadan da teklif kuralı sınanabilir. Teklif kuralı uygulama
/// katmanında (TeklifServisi içinde) yazıldığı için iki veritabanında
/// da aynı şekilde çalışır.
/// </summary>
public abstract class TestTemeli : IDisposable
{
    private readonly string _veritabaniDosyasi;

    /// <summary>Testin ana veritabanı bağlamı.</summary>
    protected MuzayedeContext Db { get; }

    /// <summary>Teklif verme işlemlerini yapan servis.</summary>
    protected TeklifServisi TeklifServisi { get; }

    /// <summary>Açık artırma kapatma işlemlerini yapan servis.</summary>
    protected MuzayedeServisi MuzayedeServisi { get; }

    protected TestTemeli()
    {
        _veritabaniDosyasi = Path.Combine(
            Path.GetTempPath(), $"muzayede_test_{Guid.NewGuid():N}.db");

        Db = YeniContext();
        Db.Database.EnsureCreated();

        TeklifServisi = new TeklifServisi(Db, NullLogger<TeklifServisi>.Instance);
        MuzayedeServisi = new MuzayedeServisi(Db, NullLogger<MuzayedeServisi>.Instance);
    }

    /// <summary>
    /// Aynı veritabanına bağlanan YENİ bir bağlam oluşturur.
    /// Eşzamanlılık (aynı anda teklif verme) senaryosunu taklit etmek için gereklidir;
    /// çünkü bir DbContext aynı anda birden fazla iş parçacığında kullanılamaz.
    /// </summary>
    protected MuzayedeContext YeniContext()
    {
        var secenekler = new DbContextOptionsBuilder<MuzayedeContext>()
            .UseSqlite($"Data Source={_veritabaniDosyasi};Default Timeout=10")
            .Options;

        return new MuzayedeContext(secenekler);
    }

    /// <summary>Aynı veritabanı üzerinde çalışan yeni bir teklif servisi döner.</summary>
    protected (MuzayedeContext db, TeklifServisi servis) YeniTeklifServisi()
    {
        var db = YeniContext();
        return (db, new TeklifServisi(db, NullLogger<TeklifServisi>.Instance));
    }

    /// <summary>Test için örnek kullanıcı ekler.</summary>
    protected Kullanici KullaniciEkle(string kullaniciAdi)
    {
        var kullanici = new Kullanici
        {
            KullaniciAdi = kullaniciAdi,
            Eposta = $"{kullaniciAdi}@test.local",
            SifreHash = "test-hash",
            Rol = KullaniciRolu.Kullanici
        };

        Db.Kullanicilar.Add(kullanici);
        Db.SaveChanges();

        return kullanici;
    }

    /// <summary>Test için örnek ürün ekler.</summary>
    protected Urun UrunEkle(decimal baslangicFiyati, DateTime bitisTarihi,
        decimal? mevcutEnYuksekTeklif = null, UrunDurumu durum = UrunDurumu.Aktif)
    {
        var urun = new Urun
        {
            UrunAdi = "Test Ürünü",
            Aciklama = "Test açıklaması",
            BaslangicFiyati = baslangicFiyati,
            MevcutEnYuksekTeklif = mevcutEnYuksekTeklif,
            BaslangicTarihi = DateTime.Now.AddDays(-1),
            BitisTarihi = bitisTarihi,
            Durum = durum
        };

        Db.Urunler.Add(urun);
        Db.SaveChanges();

        return urun;
    }

    /// <summary>Ürünün veritabanındaki son hâlini okur.</summary>
    protected async Task<Urun> UrunuOkuAsync(int urunID)
    {
        await using var db = YeniContext();

        return await db.Urunler.AsNoTracking().FirstAsync(u => u.UrunID == urunID);
    }

    /// <summary>Ürüne kaydedilmiş teklif tutarlarını eski → yeni sırada okur.</summary>
    protected async Task<List<decimal>> TeklifTutarlariniOkuAsync(int urunID)
    {
        await using var db = YeniContext();

        return await db.Teklifler
            .AsNoTracking()
            .Where(t => t.UrunID == urunID)
            .OrderBy(t => t.TeklifID)
            .Select(t => t.TeklifTutari)
            .ToListAsync();
    }

    public void Dispose()
    {
        Db.Dispose();

        // Geçici veritabanı dosyasını sil.
        if (File.Exists(_veritabaniDosyasi))
        {
            try
            {
                File.Delete(_veritabaniDosyasi);
            }
            catch (IOException)
            {
                // Dosya kilitliyse sorun değil, geçici klasörde kalır.
            }
        }

        GC.SuppressFinalize(this);
    }
}
