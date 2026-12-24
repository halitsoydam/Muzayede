using System.ComponentModel.DataAnnotations.Schema;

namespace Muzayede.Web.Models;

/// <summary>
/// Açık artırmanın durumu. Veritabanında "Aktif" / "Kapandi" metni olarak saklanır.
/// </summary>
public enum UrunDurumu
{
    /// <summary>Teklif kabul eden açık artırma.</summary>
    Aktif = 0,

    /// <summary>Süresi dolmuş veya yönetici tarafından kapatılmış açık artırma.</summary>
    Kapandi = 1
}

/// <summary>
/// Urunler tablosunu temsil eder: açık artırmaya çıkarılan ürün.
/// </summary>
public class Urun
{
    /// <summary>Birincil anahtar (identity).</summary>
    public int UrunID { get; set; }

    /// <summary>Ürünün adı.</summary>
    public string UrunAdi { get; set; } = string.Empty;

    /// <summary>Ürünün açıklaması (zorunlu değil).</summary>
    public string? Aciklama { get; set; }

    /// <summary>Müzayedenin başladığı fiyat (ilk teklif bu tutardan büyük olmalıdır).</summary>
    public decimal BaslangicFiyati { get; set; }

    /// <summary>
    /// Şu anki en yüksek teklif. Hiç teklif verilmemişse NULL'dır
    /// (bu durumda karşılaştırma için BaslangicFiyati kullanılır).
    /// </summary>
    public decimal? MevcutEnYuksekTeklif { get; set; }

    /// <summary>Açık artırmanın başlama tarihi.</summary>
    public DateTime BaslangicTarihi { get; set; } = DateTime.Now;

    /// <summary>Açık artırmanın bitiş tarihi (bu tarihten sonra teklif alınmaz).</summary>
    public DateTime BitisTarihi { get; set; }

    /// <summary>Açık artırma açık mı, kapanmış mı?</summary>
    public UrunDurumu Durum { get; set; } = UrunDurumu.Aktif;

    /// <summary>Kapanan açık artırmayı kazanan kullanıcı (teklif yoksa NULL).</summary>
    public int? KazananKullaniciID { get; set; }

    /// <summary>Kazanan kullanıcı nesnesi (ilişki).</summary>
    public Kullanici? KazananKullanici { get; set; }

    /// <summary>Bu ürüne verilen teklifler.</summary>
    public List<Teklif> Teklifler { get; set; } = new();

    // ---------------------------------------------------------------------
    // Aşağıdaki alanlar veritabanına kaydedilmez, sadece ekranda kolaylık için.
    // ---------------------------------------------------------------------

    /// <summary>Bu ürüne şu anda teklif verilebilir mi?</summary>
    [NotMapped]
    public bool TeklifAlinabilirMi => Durum == UrunDurumu.Aktif && BitisTarihi > DateTime.Now;

    /// <summary>
    /// Teklif verilecekken karşılaştırılacak tutar:
    /// teklif varsa mevcut en yüksek teklif, yoksa başlangıç fiyatı.
    /// </summary>
    [NotMapped]
    public decimal GuncelFiyat => MevcutEnYuksekTeklif ?? BaslangicFiyati;

    /// <summary>Bu ürüne hiç teklif verilmiş mi?</summary>
    [NotMapped]
    public bool TeklifVarMi => MevcutEnYuksekTeklif.HasValue;
}
