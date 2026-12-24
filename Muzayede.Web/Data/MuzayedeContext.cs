using Microsoft.EntityFrameworkCore;
using Muzayede.Web.Models;

namespace Muzayede.Web.Data;

/// <summary>
/// Entity Framework Core'un veritabanı kapısıdır.
/// Kullanicilar / Urunler / Teklifler tablolarını C# sınıflarına bağlar ve
/// tablo kısıtlamalarını (CHECK, UNIQUE, ilişkiler) tanımlar.
///
/// Not: Bu sınıftaki tanımlar SSMS'te çalıştırılan Veritabani/MuzayedeDB.sql
/// betiği ile birebir aynıdır. Şemayı SQL betiği oluşturur; EF sadece kullanır.
/// </summary>
public class MuzayedeContext : DbContext
{
    public MuzayedeContext(DbContextOptions<MuzayedeContext> secenekler)
        : base(secenekler)
    {
    }

    /// <summary>Kullanicilar tablosu.</summary>
    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();

    /// <summary>Urunler tablosu.</summary>
    public DbSet<Urun> Urunler => Set<Urun>();

    /// <summary>Teklifler tablosu.</summary>
    public DbSet<Teklif> Teklifler => Set<Teklif>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // -----------------------------------------------------------------
        // Kullanicilar
        // -----------------------------------------------------------------
        modelBuilder.Entity<Kullanici>(varlik =>
        {
            varlik.ToTable("Kullanicilar", tablo =>
            {
                tablo.HasCheckConstraint("CK_Kullanicilar_Rol", "[Rol] IN ('Kullanici','Yonetici')");
            });

            varlik.HasKey(k => k.KullaniciID);

            varlik.Property(k => k.KullaniciAdi).HasMaxLength(50).IsRequired();
            varlik.Property(k => k.Eposta).HasMaxLength(150).IsRequired();
            varlik.Property(k => k.SifreHash).HasMaxLength(500).IsRequired();
            varlik.Property(k => k.Rol)
                .HasConversion<string>()   // veritabanında "Kullanici" / "Yonetici" yazar
                .HasMaxLength(20)
                .IsRequired();

            // Aynı kullanıcı adı veya e-posta iki kez kayıt olamaz.
            varlik.HasIndex(k => k.KullaniciAdi).IsUnique();
            varlik.HasIndex(k => k.Eposta).IsUnique();
        });

        // -----------------------------------------------------------------
        // Urunler
        // -----------------------------------------------------------------
        modelBuilder.Entity<Urun>(varlik =>
        {
            varlik.ToTable("Urunler", tablo =>
            {
                tablo.HasCheckConstraint("CK_Urunler_BaslangicFiyati", "[BaslangicFiyati] > 0");
                tablo.HasCheckConstraint("CK_Urunler_MevcutTeklif",
                    "[MevcutEnYuksekTeklif] IS NULL OR [MevcutEnYuksekTeklif] > 0");
                tablo.HasCheckConstraint("CK_Urunler_Tarih", "[BitisTarihi] > [BaslangicTarihi]");
                tablo.HasCheckConstraint("CK_Urunler_Durum", "[Durum] IN ('Aktif','Kapandi')");
            });

            varlik.HasKey(u => u.UrunID);

            varlik.Property(u => u.UrunAdi).HasMaxLength(100).IsRequired();
            varlik.Property(u => u.Aciklama).HasMaxLength(1000);
            varlik.Property(u => u.BaslangicFiyati).HasColumnType("decimal(18,2)").IsRequired();
            varlik.Property(u => u.MevcutEnYuksekTeklif).HasColumnType("decimal(18,2)");
            varlik.Property(u => u.Durum)
                .HasConversion<string>()   // veritabanında "Aktif" / "Kapandi" yazar
                .HasMaxLength(20)
                .IsRequired();

            // Kazanan kullanıcı silinirse ürünün kazanan bilgisi bozulmasın diye Restrict.
            varlik.HasOne(u => u.KazananKullanici)
                .WithMany()
                .HasForeignKey(u => u.KazananKullaniciID)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // -----------------------------------------------------------------
        // Teklifler
        // -----------------------------------------------------------------
        modelBuilder.Entity<Teklif>(varlik =>
        {
            varlik.ToTable("Teklifler", tablo =>
            {
                tablo.HasCheckConstraint("CK_Teklifler_Tutar", "[TeklifTutari] > 0");
            });

            varlik.HasKey(t => t.TeklifID);

            varlik.Property(t => t.TeklifTutari).HasColumnType("decimal(18,2)").IsRequired();
            varlik.Property(t => t.TeklifTarihi).IsRequired();

            // Bir ürünün teklifleri, ürün silinirse birlikte silinir.
            varlik.HasOne(t => t.Urun)
                .WithMany(u => u.Teklifler)
                .HasForeignKey(t => t.UrunID)
                .OnDelete(DeleteBehavior.Cascade);

            // Kullanıcı silinemesin (teklif geçmişi kaybolmasın).
            varlik.HasOne(t => t.Kullanici)
                .WithMany(k => k.Teklifler)
                .HasForeignKey(t => t.KullaniciID)
                .OnDelete(DeleteBehavior.Restrict);

            // Aynı ürüne aynı tutarda iki teklif verilemez (kuralın veritabanı güvencesi).
            varlik.HasIndex(t => new { t.UrunID, t.TeklifTutari }).IsUnique();
        });
    }
}
