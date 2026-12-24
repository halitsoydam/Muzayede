using Microsoft.EntityFrameworkCore;
using Muzayede.Web.Models;

namespace Muzayede.Tests;

/// <summary>
/// Süresi dolan açık artırmaların kapatılması ve kazananın belirlenmesi testleri.
/// </summary>
public class MuzayedeKapatmaTestleri : TestTemeli
{
    [Fact]
    public async Task SuresiDolanUrun_OtomatikKapatilir_VeKazananBelirlenir()
    {
        var ayse = KullaniciEkle("ayse");
        var mehmet = KullaniciEkle("mehmet");

        // Süresi dolmuş ama hâlâ "Aktif" görünen ürün (teklifleri elle ekliyoruz).
        var urun = UrunEkle(1000m, DateTime.Now.AddMinutes(-10), mevcutEnYuksekTeklif: 1500m);

        Db.Teklifler.AddRange(
            new Teklif { UrunID = urun.UrunID, KullaniciID = ayse.KullaniciID, TeklifTutari = 1200m, TeklifTarihi = DateTime.Now.AddHours(-3) },
            new Teklif { UrunID = urun.UrunID, KullaniciID = mehmet.KullaniciID, TeklifTutari = 1500m, TeklifTarihi = DateTime.Now.AddHours(-1) });
        await Db.SaveChangesAsync();

        // Arka plan servisinin çağırdığı metot
        var kapatilanSayisi = await MuzayedeServisi.SuresiBitenleriKapatAsync();

        Assert.Equal(1, kapatilanSayisi);

        var urunSon = await UrunuOkuAsync(urun.UrunID);
        Assert.Equal(UrunDurumu.Kapandi, urunSon.Durum);
        Assert.Equal(mehmet.KullaniciID, urunSon.KazananKullaniciID);
        Assert.Equal(1500m, urunSon.MevcutEnYuksekTeklif);
    }

    [Fact]
    public async Task SuresiDolmamisUrun_Kapatilmaz()
    {
        var kullanici = KullaniciEkle("ayse");
        var urun = UrunEkle(1000m, DateTime.Now.AddHours(3));

        await TeklifServisi.TeklifVerAsync(urun.UrunID, kullanici.KullaniciID, 1100m);

        var kapatilanSayisi = await MuzayedeServisi.SuresiBitenleriKapatAsync();

        Assert.Equal(0, kapatilanSayisi);
        Assert.Equal(UrunDurumu.Aktif, (await UrunuOkuAsync(urun.UrunID)).Durum);
    }

    [Fact]
    public async Task TeklifAlmayanUrun_Kapatilir_KazananiOlmaz()
    {
        var urun = UrunEkle(1000m, DateTime.Now.AddMinutes(-5));

        await MuzayedeServisi.KapatAsync(urun.UrunID);

        var urunSon = await UrunuOkuAsync(urun.UrunID);
        Assert.Equal(UrunDurumu.Kapandi, urunSon.Durum);
        Assert.Null(urunSon.KazananKullaniciID);
        Assert.Null(urunSon.MevcutEnYuksekTeklif);
    }

    [Fact]
    public async Task KapananUrun_TekrarKapatilamaz()
    {
        var urun = UrunEkle(1000m, DateTime.Now.AddMinutes(-5));

        var birinci = await MuzayedeServisi.KapatAsync(urun.UrunID);
        var ikinci = await MuzayedeServisi.KapatAsync(urun.UrunID);

        Assert.True(birinci);
        Assert.False(ikinci);
    }

    [Fact]
    public async Task KapananUrun_TeklifKabulEtmez()
    {
        var kullanici = KullaniciEkle("ayse");
        var urun = UrunEkle(1000m, DateTime.Now.AddHours(2));

        await TeklifServisi.TeklifVerAsync(urun.UrunID, kullanici.KullaniciID, 1200m);

        // Yönetici açık artırmayı elle kapatıyor
        await MuzayedeServisi.KapatAsync(urun.UrunID);

        var sonuc = await TeklifServisi.TeklifVerAsync(urun.UrunID, kullanici.KullaniciID, 5000m);

        Assert.False(sonuc.Basarili);
        Assert.Contains("kapanmıştır", sonuc.Hata);
    }

    [Fact]
    public async Task KapananUrunun_SonTeklifiSonucSayfasindaGorunur()
    {
        var ayse = KullaniciEkle("ayse");
        var mehmet = KullaniciEkle("mehmet");

        // Açık artırma açıkken teklifler verilir.
        var urun = UrunEkle(1000m, DateTime.Now.AddHours(2));

        await TeklifServisi.TeklifVerAsync(urun.UrunID, ayse.KullaniciID, 1200m);
        await TeklifServisi.TeklifVerAsync(urun.UrunID, mehmet.KullaniciID, 1350m);

        // Yönetici açık artırmayı kapatır (erken kapatma).
        var kapandi = await MuzayedeServisi.KapatAsync(urun.UrunID);
        Assert.True(kapandi);

        await using var db = YeniContext();

        var sonuc = await db.Urunler
            .AsNoTracking()
            .Include(u => u.KazananKullanici)
            .FirstAsync(u => u.UrunID == urun.UrunID);

        Assert.Equal(UrunDurumu.Kapandi, sonuc.Durum);
        Assert.Equal(1350m, sonuc.MevcutEnYuksekTeklif);
        Assert.NotNull(sonuc.KazananKullanici);
        Assert.Equal("mehmet", sonuc.KazananKullanici!.KullaniciAdi);
    }
}
