using System.Security.Claims;

namespace Muzayede.Web.Yardimcilar;

/// <summary>
/// Giriş yapan kullanıcının bilgilerini çerezdeki (cookie) talepten okumak için
/// kullanılan küçük yardımcı metotlar.
/// </summary>
public static class TalepUzantilari
{
    /// <summary>Giriş yapan kullanıcının numarası; giriş yoksa null.</summary>
    public static int? KullaniciID(this ClaimsPrincipal kullanici)
    {
        var deger = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(deger, out var id) ? id : null;
    }

    /// <summary>Giriş yapan kullanıcının adı.</summary>
    public static string KullaniciAdi(this ClaimsPrincipal kullanici)
        => kullanici.FindFirstValue(ClaimTypes.Name) ?? "Misafir";

    /// <summary>Giriş yapan kullanıcının rolü ("Kullanici" veya "Yonetici").</summary>
    public static string Rol(this ClaimsPrincipal kullanici)
        => kullanici.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

    /// <summary>Kullanıcı yönetici mi?</summary>
    public static bool YoneticiMi(this ClaimsPrincipal kullanici)
        => kullanici.IsInRole("Yonetici");
}
