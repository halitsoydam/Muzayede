namespace Muzayede.Web.Servisler;

/// <summary>
/// Uygulama çalışırken arka planda dönen basit bir iş (BackgroundService).
/// 30 saniyede bir veritabanına bakar; süresi dolmuş açık artırmaları
/// otomatik olarak kapatır ve kazananı belirler.
///
/// Bu servis çalışmadığında bile yönetici panelindeki "Kapat" butonu
/// aynı işi yapar, yani sistem tek başına ayakta kalır.
/// </summary>
public class OtomatikKapatmaIsi : BackgroundService
{
    private static readonly TimeSpan KontrolAraligi = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _kapsamFabrikasi;
    private readonly ILogger<OtomatikKapatmaIsi> _gunluk;

    public OtomatikKapatmaIsi(IServiceScopeFactory kapsamFabrikasi,
        ILogger<OtomatikKapatmaIsi> gunluk)
    {
        _kapsamFabrikasi = kapsamFabrikasi;
        _gunluk = gunluk;
    }

    protected override async Task ExecuteAsync(CancellationToken durdurmaTokeni)
    {
        while (!durdurmaTokeni.IsCancellationRequested)
        {
            try
            {
                // İstek dışında çalıştığımız için kendi kapsamımızı (scope) oluşturuyoruz.
                using var kapsam = _kapsamFabrikasi.CreateScope();
                var muzayedeServisi = kapsam.ServiceProvider.GetRequiredService<MuzayedeServisi>();

                await muzayedeServisi.SuresiBitenleriKapatAsync();
            }
            catch (Exception ex)
            {
                _gunluk.LogError(ex, "Otomatik kapatma sırasında hata oluştu.");
            }

            try
            {
                await Task.Delay(KontrolAraligi, durdurmaTokeni);
            }
            catch (TaskCanceledException)
            {
                // Uygulama kapanıyor, sorun yok.
                break;
            }
        }
    }
}
