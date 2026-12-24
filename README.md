# Müzayede — Açık Artırma Sistemi

ASP.NET Core MVC (.NET 8) ile geliştirilmiş bir açık artırma uygulaması. Kullanıcılar kayıt olur, devam eden açık artırmalara göz atar ve teklif verir. Yöneticiler ürün ekler, açık artırmaları kapatır ve sonuçları görür.

## Özellikler

- Kayıt, giriş ve çıkış (cookie tabanlı kimlik doğrulama, PBKDF2 ile parola karması)
- Devam eden açık artırmaların listesi ve ürün detay sayfası
- Teklif verme: yeni teklif, mevcut en yüksek tekliften (ya da ilk teklifte başlangıç fiyatından) kesinlikle büyük olmalıdır
- Aynı anda gelen tekliflerde bayat fiyat kontrolü (işlem ve satır kilidi ile)
- "Katıldıklarım" ve "Tekliflerim" sayfaları
- Yönetici paneli: ürün ekleme, düzenleme, silme; teklifleri görme, açık artırmayı kapatma, sonuçlar
- Süresi dolan açık artırmaları arka planda otomatik kapatan servis
- Tüm POST isteklerinde CSRF koruması
- SQLite deneme modunda örnek veriler

## Teknolojiler

- C# · .NET 8 · ASP.NET Core MVC · Razor
- Entity Framework Core 8
- Microsoft SQL Server (varsayılan) veya SQLite (deneme modu)
- xUnit ile birim testleri

## Çalıştırma

1. **SQL Server ile (varsayılan):** SSMS'te `Muzayede.Web/Veritabani/MuzayedeDB.sql` betiğini çalıştırın. Bağlantı dizesi `Muzayede.Web/appsettings.json` içindedir.
2. **SQLite ile (hızlı deneme):** `Muzayede.Web/appsettings.json` içinde `"Saglayici": "SqlServer"` değerini `"Sqlite"` yapın ve bağlantı dizesini `Data Source=muzayede_dev.db` olarak değiştirin. Tablolar ve örnek veriler açılışta otomatik oluşur.

```bash
dotnet run --project Muzayede.Web
```

Uygulama `http://localhost:5555` adresinde açılır. Windows'ta `baslat.bat` dosyası da derleyip çalıştırır.

## Örnek hesaplar

SQLite deneme modunda (ve SQL betiğinde) hazır gelen hesapların şifresi `123456`'dır:

| E-posta | Rol |
| --- | --- |
| `admin@muzayede.local` | Yönetici |
| `ayse@ornek.com` | Kullanıcı |

## Testler

```bash
dotnet test
```

## Proje yapısı

```
Muzayede.sln
Muzayede.Web/
  Controllers/   Home, Hesap, Muzayede, Hesabim, Yonetici
  Models/        Kullanıcı, Urun, Teklif ve form modelleri
  Servisler/     TeklifServisi, MuzayedeServisi, OtomatikKapatmaIsi
  Data/          MuzayedeContext, SqlSorgulari, VeriTohumu
  Veritabani/    MuzayedeDB.sql (SQL Server betiği)
  Views/         Razor sayfaları
Muzayede.Tests/  Teklif kuralları ve otomatik kapatma testleri
baslat.bat       Windows'ta derle ve çalıştır
```
