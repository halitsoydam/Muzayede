namespace Muzayede.Web.Models;

/// <summary>
/// Ürün detay sayfasında gösterilen her şey.
/// Başka kullanıcıların teklif bilgileri burada YER ALMAZ;
/// yalnızca giriş yapan kullanıcının kendi teklifleri listelenir.
/// </summary>
public class UrunDetay
{
    /// <summary>Görüntülenen ürün.</summary>
    public Urun Urun { get; set; } = null!;

    /// <summary>Ürüne verilen toplam teklif sayısı.</summary>
    public int TeklifSayisi { get; set; }

    /// <summary>Giriş yapan kullanıcının bu ürüne verdiği teklifler (en yeni üstte).</summary>
    public List<Teklif> KendiTekliflerim { get; set; } = new();

    /// <summary>Teklif kutusunda önerilen en küçük tutar (güncel fiyat + 1 kuruş).</summary>
    public decimal OnerilenTeklif { get; set; }
}
