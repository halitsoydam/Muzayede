using Muzayede.Web.Models;

namespace Muzayede.Tests;

/// <summary>
/// Projenin ana kuralının testleri:
/// "Yeni teklif, mevcut en yüksek tekliften kesinlikle büyük olmalıdır."
/// </summary>
public class TeklifKuraliTestleri : TestTemeli
{
    // -----------------------------------------------------------------
    // Mevcut teklif varken yapılan denemeler
    // -----------------------------------------------------------------

    [Fact]
    public async Task Teklif_MevcutEnYuksekTeklife_Esitse_Reddedilmelidir()
    {
        // Hazırlık: en yüksek teklif 1.000 TL
        var kullanici = KullaniciEkle("ayse");
        var urun = UrunEkle(500m, DateTime.Now.AddHours(2));

        var ilkSonuc = await TeklifServisi.TeklifVerAsync(urun.UrunID, kullanici.KullaniciID, 1000m);
        Assert.True(ilkSonuc.Basarili);

        // Deneme: aynı tutar (1.000 TL) → reddedilmeli
        var sonuc = await TeklifServisi.TeklifVerAsync(urun.UrunID, kullanici.KullaniciID, 1000m);

        Assert.False(sonuc.Basarili);
        Assert.Contains("büyük olmalıdır", sonuc.Hata);

        var tutarlar = await TeklifTutarlariniOkuAsync(urun.UrunID);
        Assert.Equal(new List<decimal> { 1000m }, tutarlar);
    }

    [Fact]
    public async Task Teklif_MevcutEnYuksekTekliften_Kucukse_Reddedilmelidir()
    {
        var kullanici = KullaniciEkle("ayse");
        var urun = UrunEkle(500m, DateTime.Now.AddHours(2));

        await TeklifServisi.TeklifVerAsync(urun.UrunID, kullanici.KullaniciID, 1000m);

        // 999 TL → reddedilmeli
        var sonuc = await TeklifServisi.TeklifVerAsync(urun.UrunID, kullanici.KullaniciID, 999m);

        Assert.False(sonuc.Basarili);
        Assert.Equal(1000m, (await UrunuOkuAsync(urun.UrunID)).MevcutEnYuksekTeklif);
    }

    [Fact]
    public async Task Teklif_MevcutEnYuksekTekliften_Buyukse_KabulEdilmelidir()
    {
        var kullanici = KullaniciEkle("mehmet");
        var urun = UrunEkle(500m, DateTime.Now.AddHours(2));

        await TeklifServisi.TeklifVerAsync(urun.UrunID, kullanici.KullaniciID, 1000m);

        // 1.001 TL → kabul edilmeli
        var sonuc = await TeklifServisi.TeklifVerAsync(urun.UrunID, kullanici.KullaniciID, 1001m);

        Assert.True(sonuc.Basarili, sonuc.Hata);
        Assert.Equal(1001m, sonuc.TeklifTutari);

        // Ürünün güncel en yüksek teklifi ve teklif listesi güncellenmiş olmalı
        var urunSon = await UrunuOkuAsync(urun.UrunID);
        Assert.Equal(1001m, urunSon.MevcutEnYuksekTeklif);
        Assert.Equal(new List<decimal> { 1000m, 1001m }, await TeklifTutarlariniOkuAsync(urun.UrunID));
    }

    // -----------------------------------------------------------------
    // Hiç teklif verilmemiş ürünler (başlangıç fiyatı esas alınır)
    // -----------------------------------------------------------------

    [Fact]
    public async Task IlkTeklif_BaslangicFiyatina_Esitse_Reddedilmelidir()
    {
        var kullanici = KullaniciEkle("zeynep");
        var urun = UrunEkle(2500m, DateTime.Now.AddHours(2));

        var sonuc = await TeklifServisi.TeklifVerAsync(urun.UrunID, kullanici.KullaniciID, 2500m);

        Assert.False(sonuc.Basarili);
        Assert.Contains("başlangıç fiyatından", sonuc.Hata);
        Assert.Null((await UrunuOkuAsync(urun.UrunID)).MevcutEnYuksekTeklif);
    }

    [Fact]
    public async Task IlkTeklif_BaslangicFiyatindan_Buyukse_KabulEdilmelidir()
    {
        var kullanici = KullaniciEkle("zeynep");
        var urun = UrunEkle(2500m, DateTime.Now.AddHours(2));

        var sonuc = await TeklifServisi.TeklifVerAsync(urun.UrunID, kullanici.KullaniciID, 2500.01m);

        Assert.True(sonuc.Basarili, sonuc.Hata);
        Assert.Equal(2500.01m, (await UrunuOkuAsync(urun.UrunID)).MevcutEnYuksekTeklif);
    }

    // -----------------------------------------------------------------
    // Geçersiz tutarlar
    // -----------------------------------------------------------------

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-1500)]
    public async Task SifirVeyaNegatifTeklif_Reddedilmelidir(decimal tutar)
    {
        var kullanici = KullaniciEkle("ayse");
        var urun = UrunEkle(500m, DateTime.Now.AddHours(2));

        var sonuc = await TeklifServisi.TeklifVerAsync(urun.UrunID, kullanici.KullaniciID, tutar);

        Assert.False(sonuc.Basarili);
        Assert.Contains("sıfırdan büyük", sonuc.Hata);
        Assert.Empty(await TeklifTutarlariniOkuAsync(urun.UrunID));
    }

    [Fact]
    public async Task CokBuyukTeklif_Reddedilmelidir()
    {
        var kullanici = KullaniciEkle("ayse");
        var urun = UrunEkle(500m, DateTime.Now.AddHours(2));

        var sonuc = await TeklifServisi.TeklifVerAsync(
            urun.UrunID, kullanici.KullaniciID, 999_999_999m);

        Assert.False(sonuc.Basarili);
    }

    [Fact]
    public async Task OlmayanUrune_TeklifVerilemez()
    {
        var kullanici = KullaniciEkle("ayse");

        var sonuc = await TeklifServisi.TeklifVerAsync(9999, kullanici.KullaniciID, 1000m);

        Assert.False(sonuc.Basarili);
        Assert.Contains("bulunamadı", sonuc.Hata);
    }

    // -----------------------------------------------------------------
    // Süre ve durum kontrolleri
    // -----------------------------------------------------------------

    [Fact]
    public async Task SuresiBitmisUrune_TeklifVerilemez()
    {
        var kullanici = KullaniciEkle("mehmet");

        // Bitiş tarihi geçmişte kalan ürün
        var urun = UrunEkle(800m, DateTime.Now.AddMinutes(-30));

        var sonuc = await TeklifServisi.TeklifVerAsync(urun.UrunID, kullanici.KullaniciID, 900m);

        Assert.False(sonuc.Basarili);
        Assert.Contains("süresi dolmuştur", sonuc.Hata);
        Assert.Empty(await TeklifTutarlariniOkuAsync(urun.UrunID));
    }

    [Fact]
    public async Task KapanmisUrune_TeklifVerilemez()
    {
        var kullanici = KullaniciEkle("mehmet");
        var urun = UrunEkle(800m, DateTime.Now.AddDays(2), durum: UrunDurumu.Kapandi);

        var sonuc = await TeklifServisi.TeklifVerAsync(urun.UrunID, kullanici.KullaniciID, 900m);

        Assert.False(sonuc.Basarili);
        Assert.Contains("kapanmıştır", sonuc.Hata);
    }

    // -----------------------------------------------------------------
    // Aynı kullanıcının yeniden teklif vermesi
    // -----------------------------------------------------------------

    [Fact]
    public async Task AyniKullanici_DahaYuksekTeklif_Verebilir_DahaDusukVeremez()
    {
        var kullanici = KullaniciEkle("ayse");
        var urun = UrunEkle(1000m, DateTime.Now.AddHours(3));

        // 1) İlk teklif: 1.200 TL
        var birinci = await TeklifServisi.TeklifVerAsync(urun.UrunID, kullanici.KullaniciID, 1200m);
        Assert.True(birinci.Basarili, birinci.Hata);

        // 2) Aynı kullanıcı daha yüksek teklif verir: 1.500 TL
        var ikinci = await TeklifServisi.TeklifVerAsync(urun.UrunID, kullanici.KullaniciID, 1500m);
        Assert.True(ikinci.Basarili, ikinci.Hata);

        // 3) Kendi teklifinin altında teklif veremez: 1.300 TL
        var ucuncu = await TeklifServisi.TeklifVerAsync(urun.UrunID, kullanici.KullaniciID, 1300m);
        Assert.False(ucuncu.Basarili);

        Assert.Equal(new List<decimal> { 1200m, 1500m }, await TeklifTutarlariniOkuAsync(urun.UrunID));
        Assert.Equal(1500m, (await UrunuOkuAsync(urun.UrunID)).MevcutEnYuksekTeklif);
    }

    [Fact]
    public async Task BaskaKullanici_TarafindanVerilenAyniTutar_Reddedilir()
    {
        var ayse = KullaniciEkle("ayse");
        var mehmet = KullaniciEkle("mehmet");
        var urun = UrunEkle(500m, DateTime.Now.AddHours(3));

        var birinci = await TeklifServisi.TeklifVerAsync(urun.UrunID, ayse.KullaniciID, 1000m);
        Assert.True(birinci.Basarili, birinci.Hata);

        // Mehmet aynı tutarı verirse reddedilir; 1.000,01 TL kabul edilir.
        var ayniTutar = await TeklifServisi.TeklifVerAsync(urun.UrunID, mehmet.KullaniciID, 1000m);
        Assert.False(ayniTutar.Basarili);

        var yuksekTutar = await TeklifServisi.TeklifVerAsync(urun.UrunID, mehmet.KullaniciID, 1000.01m);
        Assert.True(yuksekTutar.Basarili, yuksekTutar.Hata);
    }

    // -----------------------------------------------------------------
    // Eşzamanlılık: aynı anda birden fazla teklif
    // -----------------------------------------------------------------

    [Fact]
    public async Task EsZamanliTekliflerin_Hepsi_BayatFiyatUzerinden_KabulEdilmemeli()
    {
        // Hazırlık: mevcut en yüksek teklif 1.000 TL
        var ayse = KullaniciEkle("ayse");
        var mehmet = KullaniciEkle("mehmet");
        var urun = UrunEkle(500m, DateTime.Now.AddHours(2));

        var mevcutSonuc = await TeklifServisi.TeklifVerAsync(urun.UrunID, ayse.KullaniciID, 1000m);
        Assert.True(mevcutSonuc.Basarili, mevcutSonuc.Hata);

        // Aynı anda 6 farklı teklif gönderiyoruz (her biri kendi bağlamıyla).
        var tutarlar = new decimal[] { 1001m, 1002m, 1003m, 1004m, 1005m, 1006m };

        var gorevler = tutarlar.Select(async tutar =>
        {
            var (db, servis) = YeniTeklifServisi();
            await using (db)
            {
                var kullaniciID = tutar % 2 == 0 ? ayse.KullaniciID : mehmet.KullaniciID;
                return await servis.TeklifVerAsync(urun.UrunID, kullaniciID, tutar);
            }
        }).ToList();

        var sonuclar = await Task.WhenAll(gorevler);

        // En az bir teklif kabul edilmiş olmalı (aksi hâlde test bir şey kanıtlamaz).
        Assert.Contains(sonuclar, s => s.Basarili);

        // ASIL KONTROL: Veritabanına yazılan teklifler KESİN ARTAN olmalı.
        // Eğer biri "eski fiyat" üzerinden karar verip yazsaydı,
        // sıralama bozulurdu (örneğin 1000, 1004, 1002 gibi).
        var kaydedilenler = await TeklifTutarlariniOkuAsync(urun.UrunID);

        for (var i = 1; i < kaydedilenler.Count; i++)
        {
            Assert.True(
                kaydedilenler[i] > kaydedilenler[i - 1],
                $"Bayat fiyat üzerinden kabul edilen teklif var: {kaydedilenler[i - 1]} → {kaydedilenler[i]}");
        }

        // Ürünün güncel teklifi, kaydedilen en yüksek teklif olmalı.
        var urunSon = await UrunuOkuAsync(urun.UrunID);
        Assert.Equal(kaydedilenler[^1], urunSon.MevcutEnYuksekTeklif);
        Assert.Equal(kaydedilenler.Max(), urunSon.MevcutEnYuksekTeklif);
    }
}
