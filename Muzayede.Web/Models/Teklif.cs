namespace Muzayede.Web.Models;

/// <summary>
/// Teklifler tablosunu temsil eder: bir kullanıcının bir ürüne verdiği teklif.
/// </summary>
public class Teklif
{
    /// <summary>Birincil anahtar (identity).</summary>
    public int TeklifID { get; set; }

    /// <summary>Teklifin verildiği ürün (Urunler.UrunID).</summary>
    public int UrunID { get; set; }

    /// <summary>Teklifi veren kullanıcı (Kullanicilar.KullaniciID).</summary>
    public int KullaniciID { get; set; }

    /// <summary>Teklif edilen tutar. Her zaman 0'dan büyüktür.</summary>
    public decimal TeklifTutari { get; set; }

    /// <summary>Teklifin verildiği tarih ve saat.</summary>
    public DateTime TeklifTarihi { get; set; } = DateTime.Now;

    /// <summary>İlişkili ürün nesnesi.</summary>
    public Urun? Urun { get; set; }

    /// <summary>İlişkili kullanıcı nesnesi.</summary>
    public Kullanici? Kullanici { get; set; }
}
