using Microsoft.EntityFrameworkCore;

namespace Muzayede.Web.Data;

/// <summary>
/// Sağlayıcıya göre değişen SQL parçacıkları burada tutulur.
/// Teklif verme ve açık artırma kapatma işlemleri ürün satırını kilitleyerek çalışır.
/// </summary>
public static class SqlSorgulari
{
    /// <summary>
    /// SQL Server için ürün satırını işlem (transaction) bitene kadar kilitler.
    /// UPDLOCK : okurken güncelleme kilidi al (başka bir işlem aynı satırı güncelleyemez).
    /// HOLDLOCK: kilidi işlem bitene kadar bırakma.
    /// Böylece aynı ürüne eşzamanlı iki teklif gelirse ikincisi birincinin işlemi
    /// bitene kadar bekler ve güncel (bayat olmayan) fiyatı okuyarak karar verir.
    /// </summary>
    public const string SqlServerKilitliUrun =
        "SELECT * FROM [Urunler] WITH (UPDLOCK, HOLDLOCK) WHERE [UrunID] = {0}";

    /// <summary>
    /// SQLite (yalnızca geliştirme/deneme modu) için sade okuma.
    /// SQLite'ta yazma kilidi zaten veritabanı genelinde alındığı için
    /// işlemler birbirini bekletir.
    /// </summary>
    public const string DigerSaglayiciUrun =
        "SELECT * FROM [Urunler] WHERE [UrunID] = {0}";

    /// <summary>Çalışan veritabanı SQL Server mı? Ona göre kilitleme sorgusu seçilir.</summary>
    public static string KilitliUrunSorgusu(MuzayedeContext db)
        => db.Database.IsSqlServer() ? SqlServerKilitliUrun : DigerSaglayiciUrun;
}
