using MezatWeb.Models;

namespace MezatWeb.Data;

/// <summary>Raporlar. Hesaplar veritabanındaki v_rapor_* görünümlerinde yapılır.</summary>
public class RaporDeposu(Veritabani vt)
{
    public async Task<RaporSayfasi> SayfaAsync() => new()
    {
        Ozet = (await vt.TekAsync<RaporOzeti>("""
            SELECT COALESCE(sum(satis_tutari), 0) AS ciro, count(*) AS satis,
                   COALESCE(round(avg(satis_tutari), 0), 0) AS ortalama,
                   (SELECT count(*) FROM ilanlar WHERE durum IN ('satildi', 'satilmadi')) AS biten
              FROM v_satis_detay
            """))!,
        // Satış olmayan aylar da sıfır olarak yer alır.
        Aylar = await vt.ListeleAsync<AylikSatis>("""
            SELECT a AS ay, COALESCE(r.satis_sayisi, 0) AS satis_sayisi, COALESCE(r.toplam_ciro, 0) AS toplam_ciro
              FROM (SELECT date_trunc('month', now() AT TIME ZONE 'Europe/Istanbul') AS bu_ay) b
             CROSS JOIN generate_series(b.bu_ay - interval '11 months', b.bu_ay, interval '1 month') AS a
              LEFT JOIN v_rapor_aylik_satis r ON r.ay = a::date
             ORDER BY a
            """),
        Kategoriler = await KategorilerAsync(),
        CokTeklifAlanlar = await CokTeklifAlanlarAsync(10)
    };

    public Task<List<AylikSatis>> ButunAylarAsync() => vt.ListeleAsync<AylikSatis>(
        "SELECT ay::timestamp AS ay, satis_sayisi, toplam_ciro FROM v_rapor_aylik_satis ORDER BY ay");

    /// <summary>İlanı olmayan üst kategoriler yalnızca gruplama içindir, rapora girmez.</summary>
    public Task<List<KategoriSatisi>> KategorilerAsync() => vt.ListeleAsync<KategoriSatisi>("""
        SELECT ust_kategori, kategori_adi, ilan_sayisi, satis_sayisi, toplam_ciro, ortalama_satis
          FROM v_rapor_kategori_satis r
         WHERE ilan_sayisi > 0
            OR NOT EXISTS (SELECT 1 FROM kategoriler a WHERE a.ust_kategori_id = r.kategori_id)
         ORDER BY toplam_ciro DESC, ilan_sayisi DESC, kategori_adi
        """);

    public Task<List<CokTeklifAlan>> CokTeklifAlanlarAsync(int? adet = null) => vt.ListeleAsync<CokTeklifAlan>("""
        SELECT * FROM v_rapor_en_cok_teklif
         ORDER BY teklif_sayisi DESC, teklif_veren_sayisi DESC, ilan_id LIMIT @adet
        """, new { adet });
}
