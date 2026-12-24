namespace Muzayede.Web.Models;

/// <summary>
/// Müzayede listesinde bir ürünü ve o ürüne verilen teklif sayısını birlikte taşır.
/// </summary>
public class MuzayedeListesiSatiri
{
    public Urun Urun { get; set; } = null!;

    public int TeklifSayisi { get; set; }
}
