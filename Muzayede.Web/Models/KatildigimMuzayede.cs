namespace Muzayede.Web.Models;

/// <summary>
/// "Katıldığım Açık Artırmalar" sayfasında gösterilecek satır.
/// Bir ürünü ve giriş yapan kullanıcının o üründeki durumunu bir arada tutar.
/// </summary>
public class KatildigimMuzayede
{
    /// <summary>İlgili ürün.</summary>
    public Urun Urun { get; set; } = null!;

    /// <summary>Kullanıcının bu üründeki en yüksek teklifi.</summary>
    public decimal BenimEnYuksekTeklifim { get; set; }

    /// <summary>Kullanıcının bu ürüne verdiği teklif sayısı.</summary>
    public int TeklifSayim { get; set; }

    /// <summary>Şu anki en yüksek teklif bu kullanıcıya mı ait?</summary>
    public bool EnYuksekTeklifBenimMi { get; set; }

    /// <summary>Kapanan açık artırmayı bu kullanıcı mı kazandı?</summary>
    public bool KazananBenimMi { get; set; }
}
