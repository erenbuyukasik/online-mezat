using Dapper;

namespace MezatWeb.Data;

/// <summary>Süresi dolan mezatları arka planda kapatır; kazananı veritabanındaki prosedür belirler.</summary>
public class MezatKapatici(Veritabani vt, ILogger<MezatKapatici> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken dur)
    {
        using var zamanlayici = new PeriodicTimer(TimeSpan.FromSeconds(10));
        try
        {
            do
            {
                try
                {
                    var adet = await vt.YazAsync(null, bag =>
                        bag.QuerySingleAsync<int>("CALL suresi_dolan_mezatlari_kapat(0)"));
                    if (adet > 0) log.LogInformation("Süresi dolan {Adet} mezat kapatıldı.", adet);
                }
                catch (Exception e)
                {
                    // Veritabanına kısa süre ulaşılamazsa uygulama durmasın, sonraki turda yeniden denenir.
                    log.LogError(e, "Süresi dolan mezatlar kapatılamadı.");
                }
            }
            while (await zamanlayici.WaitForNextTickAsync(dur));
        }
        catch (OperationCanceledException)
        {
            // Uygulama kapanıyor.
        }
    }
}
