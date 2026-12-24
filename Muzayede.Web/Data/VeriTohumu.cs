using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Muzayede.Web.Models;

namespace Muzayede.Web.Data;

/// <summary>
/// Örnek (demo) kullanıcı ve ürün verileri.
/// SQLite deneme modunda ve birim testlerinde kullanılır.
/// SQL Server kullanırken örnek veriler Veritabani/MuzayedeDB.sql betiği ile eklenir.
/// </summary>
public static class VeriTohumu
{
    /// <summary>Tüm örnek hesapların şifresi. Sadece deneme içindir!</summary>
    public const string OrnekParola = "123456";

    /// <summary>
    /// Veritabanı boşsa örnek kullanıcıları, ürünleri ve teklifleri ekler.
    /// Veritabanında kayıt varsa hiçbir şey yapmaz.
    /// </summary>
    public static async Task TohumlaAsync(MuzayedeContext db, IPasswordHasher<Kullanici> hashleyici)
    {
        if (await db.Kullanicilar.AnyAsync())
        {
            return; // veritabanı zaten dolu
        }

        var simdi = DateTime.Now;

        // ---------------------------------------------------------------
        // Kullanıcılar
        // ---------------------------------------------------------------
        var admin = KullaniciOlustur("admin", "admin@muzayede.local", KullaniciRolu.Yonetici, hashleyici);
        var ayse = KullaniciOlustur("ayse", "ayse@ornek.com", KullaniciRolu.Kullanici, hashleyici);
        var mehmet = KullaniciOlustur("mehmet", "mehmet@ornek.com", KullaniciRolu.Kullanici, hashleyici);
        var zeynep = KullaniciOlustur("zeynep", "zeynep@ornek.com", KullaniciRolu.Kullanici, hashleyici);

        db.Kullanicilar.AddRange(admin, ayse, mehmet, zeynep);
        await db.SaveChangesAsync();

        // ---------------------------------------------------------------
        // Ürünler ve teklifler
        // ---------------------------------------------------------------

        // 1) Devam eden, teklif almış ürün
        var kolSaati = UrunOlustur(
            "Vintage Kol Saati",
            "1970 model, mekanik, kutusu ve belgeleri ile birlikte. Bakımları düzenli yapılmıştır.",
            1500m, simdi.AddDays(-2), simdi.AddDays(3));

        // 2) Devam eden, hiç teklif almamış ürün (ilk teklif başlangıç fiyatından büyük olmalı)
        var yemekMasasi = UrunOlustur(
            "El Yapımı Ahşap Yemek Masası",
            "Masif ceviz, 180x90 cm. Yüzeyi doğal yağ ile korunmuştur.",
            3000m, simdi.AddDays(-1), simdi.AddDays(5));

        // 3) Bitişine az kalan ürün
        var gitar = UrunOlustur(
            "Klasik Akustik Gitar",
            "Masif ladin üst kapak, 2022 üretimi. Kılıfı ve akort aleti dahildir.",
            2500m, simdi.AddDays(-3), simdi.AddMinutes(45));

        // 4) Süresi dolmuş ama hâlâ "Aktif" olan ürün:
        //    uygulama açılışında otomatik kapatma servisi bunu kapatır.
        var bisiklet = UrunOlustur(
            "Dağ Bisikleti",
            "27.5 jant, 21 vites, disk fren. Son bakımı yeni yapılmıştır.",
            800m, simdi.AddDays(-7), simdi.AddHours(-2));

        // 5) Daha önce kapanmış ve kazananı belli olan ürün (sonuç sayfası için)
        var fotografMakinesi = UrunOlustur(
            "Profesyonel Fotoğraf Makinesi",
            "Full frame gövde, 2 adet lens ve çanta ile birlikte.",
            5000m, simdi.AddDays(-10), simdi.AddDays(-3));
        fotografMakinesi.Durum = UrunDurumu.Kapandi;

        db.Urunler.AddRange(kolSaati, yemekMasasi, gitar, bisiklet, fotografMakinesi);
        await db.SaveChangesAsync();

        // Teklifler (tutarlar her üründe artan sırada olmalıdır!)
        TeklifEkle(kolSaati, ayse, 1600m, simdi.AddDays(-1));
        TeklifEkle(kolSaati, mehmet, 1750m, simdi.AddHours(-5));

        TeklifEkle(gitar, zeynep, 2600m, simdi.AddHours(-20));
        TeklifEkle(gitar, ayse, 2750m, simdi.AddHours(-3));

        TeklifEkle(bisiklet, mehmet, 850m, simdi.AddDays(-5));
        TeklifEkle(bisiklet, zeynep, 950m, simdi.AddDays(-1));

        TeklifEkle(fotografMakinesi, mehmet, 5200m, simdi.AddDays(-8));
        TeklifEkle(fotografMakinesi, ayse, 5500m, simdi.AddDays(-6));
        TeklifEkle(fotografMakinesi, mehmet, 5800m, simdi.AddDays(-4));

        // Kapanmış ürünün kazananı: en son (yani en yüksek) teklifi veren kullanıcı
        fotografMakinesi.KazananKullaniciID = mehmet.KullaniciID;

        await db.SaveChangesAsync();
    }

    private static Kullanici KullaniciOlustur(string kullaniciAdi, string eposta,
        KullaniciRolu rol, IPasswordHasher<Kullanici> hashleyici)
    {
        var kullanici = new Kullanici
        {
            KullaniciAdi = kullaniciAdi,
            Eposta = eposta,
            Rol = rol
        };

        // Şifreyi PBKDF2 ile karma hâline getirip saklıyoruz (düz metin asla saklanmaz).
        kullanici.SifreHash = hashleyici.HashPassword(kullanici, OrnekParola);
        return kullanici;
    }

    private static Urun UrunOlustur(string ad, string aciklama, decimal baslangicFiyati,
        DateTime baslangicTarihi, DateTime bitisTarihi)
    {
        return new Urun
        {
            UrunAdi = ad,
            Aciklama = aciklama,
            BaslangicFiyati = baslangicFiyati,
            BaslangicTarihi = baslangicTarihi,
            BitisTarihi = bitisTarihi,
            Durum = UrunDurumu.Aktif
        };
    }

    /// <summary>Bir teklif ekler ve ürünün güncel en yüksek teklifini günceller.</summary>
    private static void TeklifEkle(Urun urun, Kullanici kullanici, decimal tutar, DateTime tarih)
    {
        urun.Teklifler.Add(new Teklif
        {
            UrunID = urun.UrunID,
            KullaniciID = kullanici.KullaniciID,
            TeklifTutari = tutar,
            TeklifTarihi = tarih
        });

        urun.MevcutEnYuksekTeklif = tutar;
    }
}
