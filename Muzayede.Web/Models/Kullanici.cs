namespace Muzayede.Web.Models;

/// <summary>
/// Kullanıcının sistemdeki rolü. Veritabanında "Kullanici" / "Yonetici" metni olarak saklanır.
/// </summary>
public enum KullaniciRolu
{
    /// <summary>Normal kullanıcı: ürünleri görür ve teklif verir.</summary>
    Kullanici = 0,

    /// <summary>Yönetici: ürün ekler, düzenler, açık artırmayı kapatır.</summary>
    Yonetici = 1
}

/// <summary>
/// Kullanicilar tablosunu temsil eder. Kayıt olan her kişi burada bir satırdır.
/// Şifre asla düz metin saklanmaz; sadece PBKDF2 ile üretilmiş karma (hash) saklanır.
/// </summary>
public class Kullanici
{
    /// <summary>Birincil anahtar (identity).</summary>
    public int KullaniciID { get; set; }

    /// <summary>Ekranda görünen kullanıcı adı (benzersiz).</summary>
    public string KullaniciAdi { get; set; } = string.Empty;

    /// <summary>Giriş için kullanılan e-posta adresi (benzersiz).</summary>
    public string Eposta { get; set; } = string.Empty;

    /// <summary>Şifrenin PBKDF2 karma değeri (düz metin şifre burada tutulmaz).</summary>
    public string SifreHash { get; set; } = string.Empty;

    /// <summary>Kullanıcının rolü (yetki kontrolü sunucu tarafında bu alanla yapılır).</summary>
    public KullaniciRolu Rol { get; set; } = KullaniciRolu.Kullanici;

    /// <summary>Bu kullanıcının verdiği teklifler.</summary>
    public List<Teklif> Teklifler { get; set; } = new();
}
