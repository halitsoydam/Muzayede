namespace Muzayede.Web.Servisler;

/// <summary>
/// Teklif verme işleminin sonucu. Başarılıysa <see cref="Basarili"/> true olur,
/// başarısızsa <see cref="Hata"/> alanında Türkçe hata mesajı bulunur.
/// </summary>
public class TeklifSonucu
{
    /// <summary>Teklif kabul edildi mi?</summary>
    public bool Basarili { get; private set; }

    /// <summary>Kabul edilmediyse kullanıcıya gösterilecek Türkçe mesaj.</summary>
    public string Hata { get; private set; } = string.Empty;

    /// <summary>Kabul edilen teklifin tutarı.</summary>
    public decimal TeklifTutari { get; private set; }

    public static TeklifSonucu Basari(decimal tutar)
        => new() { Basarili = true, TeklifTutari = tutar };

    public static TeklifSonucu Basarisiz(string mesaj)
        => new() { Basarili = false, Hata = mesaj };
}
