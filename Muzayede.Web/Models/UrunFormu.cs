using System.ComponentModel.DataAnnotations;
using Muzayede.Web.Yardimcilar;

namespace Muzayede.Web.Models;

/// <summary>
/// Yönetici panelindeki ürün ekleme / düzenleme formunun alanları.
/// Tarih ve fiyat kontrolleri <see cref="Validate"/> metodunda birlikte yapılır.
/// </summary>
public class UrunFormu : IValidatableObject
{
    /// <summary>0 ise yeni ürün eklenir, doluysa mevcut ürün düzenlenir.</summary>
    public int UrunID { get; set; }

    [Required(ErrorMessage = "Ürün adı zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Ürün adı 3 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Ürün Adı")]
    public string UrunAdi { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Açıklama en fazla 1000 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Required(ErrorMessage = "Başlangıç fiyatı zorunludur.")]
    [Range(typeof(decimal), "0.01", "100000000",
        ErrorMessage = "Başlangıç fiyatı 0,01 ile 100.000.000 TL arasında olmalıdır.")]
    [Display(Name = "Başlangıç Fiyatı (TL)")]
    public decimal BaslangicFiyati { get; set; }

    [Required(ErrorMessage = "Başlangıç tarihi zorunludur.")]
    [Display(Name = "Başlangıç Tarihi")]
    public DateTime BaslangicTarihi { get; set; } = DateTime.Now;

    [Required(ErrorMessage = "Bitiş tarihi zorunludur.")]
    [Display(Name = "Bitiş Tarihi")]
    public DateTime BitisTarihi { get; set; } = DateTime.Now.AddDays(7);

    /// <summary>
    /// Düzenleme ekranında ürünün mevcut en yüksek teklifi.
    /// Controller tarafından doldurulur; başlangıç fiyatı bunun altında kalmalıdır.
    /// </summary>
    public decimal? MevcutEnYuksekTeklif { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext dogrulamaBaglami)
    {
        if (BitisTarihi <= BaslangicTarihi)
        {
            yield return new ValidationResult(
                "Bitiş tarihi, başlangıç tarihinden sonra olmalıdır.",
                new[] { nameof(BitisTarihi) });
        }

        // Teklif almış bir üründe başlangıç fiyatı, mevcut en yüksek teklifin altında kalmalıdır.
        if (MevcutEnYuksekTeklif.HasValue && BaslangicFiyati >= MevcutEnYuksekTeklif.Value)
        {
            yield return new ValidationResult(
                $"Bu ürüne {Bicimlendirme.Fiyat(MevcutEnYuksekTeklif)} tutarında teklif verilmiş. " +
                "Başlangıç fiyatı bundan küçük olmalıdır.",
                new[] { nameof(BaslangicFiyati) });
        }
    }
}
