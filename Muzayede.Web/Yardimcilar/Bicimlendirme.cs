using System.Globalization;

namespace Muzayede.Web.Yardimcilar;

/// <summary>
/// Ekranda Türkçe biçim göstermek için kullanılan küçük yardımcı sınıf.
///
/// Neden gerekli? Uygulamanın saat/tarih ve sayı ayrıştırması (form verisi okunurken)
/// İngilizce biçime ayarlanmıştır; böylece HTML formlarındaki "1234.50" gibi değerler
/// sorunsuz okunur. Ekranda ise fiyatları "1.234,50 TL" şeklinde göstermek istiyoruz.
/// </summary>
public static class Bicimlendirme
{
    private static readonly CultureInfo TurkceKultur = new("tr-TR");

    /// <summary>1234.5 -> "1.234,50 TL" | null -> "-"</summary>
    public static string Fiyat(decimal? tutar)
    {
        return tutar.HasValue
            ? tutar.Value.ToString("N2", TurkceKultur) + " TL"
            : "-";
    }

    /// <summary>01.05.2026 18:30</summary>
    public static string Tarih(DateTime tarih) => tarih.ToString("dd.MM.yyyy HH:mm");

    /// <summary>Tarih kutusu (datetime-local) için "yyyy-MM-ddTHH:mm" biçimi.</summary>
    public static string TarihKutusu(DateTime tarih) => tarih.ToString("yyyy-MM-ddTHH:mm");

    /// <summary>Bitişe kalan süreyi insan dilinde yazar: "2 gün 3 saat kaldı".</summary>
    public static string KalanSure(DateTime bitisTarihi)
    {
        var kalan = bitisTarihi - DateTime.Now;

        if (kalan <= TimeSpan.Zero)
        {
            return "Süre doldu";
        }

        if (kalan.TotalDays >= 1)
        {
            return $"{(int)kalan.TotalDays} gün {kalan.Hours} saat kaldı";
        }

        if (kalan.TotalHours >= 1)
        {
            return $"{(int)kalan.TotalHours} saat {kalan.Minutes} dakika kaldı";
        }

        return $"{Math.Max(1, (int)kalan.TotalMinutes)} dakika kaldı";
    }
}
