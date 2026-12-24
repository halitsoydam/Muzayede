using System.ComponentModel.DataAnnotations;

namespace Muzayede.Web.Models;

/// <summary>Ürün detay sayfasındaki "Teklif Ver" formunun alanları.</summary>
public class TeklifFormu
{
    /// <summary>Teklif verilen ürünün numarası.</summary>
    public int UrunID { get; set; }

    [Required(ErrorMessage = "Teklif tutarı zorunludur.")]
    [Range(typeof(decimal), "0.01", "100000000",
        ErrorMessage = "Teklif tutarı 0,01 ile 100.000.000 TL arasında olmalıdır.")]
    [Display(Name = "Teklifiniz (TL)")]
    public decimal Tutar { get; set; }
}
