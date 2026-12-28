using MezatWeb.Models;

namespace MezatWeb.Data;

/// <summary>Üç rolün panelinde gösterilen özetler.</summary>
public class PanelDeposu(Veritabani vt)
{
    public async Task<AdminPaneli> AdminAsync() => new()
    {
        Ozet = (await vt.TekAsync<AdminOzeti>("""
            SELECT (SELECT count(*) FROM kullanicilar WHERE aktif)            AS aktif_kullanici,
                   (SELECT count(*) FROM ilanlar WHERE durum = 'aktif')       AS aktif_ilan,
                   (SELECT count(*) FROM ilanlar WHERE durum = 'beklemede')   AS bekleyen_ilan,
                   (SELECT count(*) FROM satislar)                            AS satis,
                   (SELECT COALESCE(sum(satis_tutari), 0) FROM v_satis_detay) AS ciro
            """))!,
        SonKullanicilar = await vt.ListeleAsync<Kullanici>("""
            SELECT k.kullanici_id, k.ad, k.soyad, k.kullanici_adi, k.aktif, k.kayit_tarihi, r.rol_adi
              FROM kullanicilar k JOIN roller r USING (rol_id)
             ORDER BY k.kayit_tarihi DESC LIMIT 6
            """),
        SonIslemler = await vt.ListeleAsync<LogSatiri>("""
            SELECT l.islem_tarihi, l.tablo_adi, l.kayit_id, l.islem, k.kullanici_adi
              FROM islem_loglari l LEFT JOIN kullanicilar k USING (kullanici_id)
             ORDER BY l.log_id DESC LIMIT 8
            """)
    };

    public async Task<ModeratorPaneli> ModeratorAsync(int moderatorId) => new()
    {
        Bekleyenler = await vt.ListeleAsync<IlanOzeti>("""
            SELECT ilan_id, baslik, durum, kategori_adi, satici, kapak_gorseli, guncel_fiyat, olusturma_tarihi, bitis_tarihi
              FROM v_ilan_listesi WHERE durum = 'beklemede' ORDER BY olusturma_tarihi
            """),
        SonKararlar = await vt.ListeleAsync<IlanOzeti>("""
            SELECT v.ilan_id, v.baslik, v.durum, v.kategori_adi, v.satici, v.kapak_gorseli, v.karar_tarihi, v.red_nedeni
              FROM v_ilan_listesi v JOIN ilanlar i USING (ilan_id)
             WHERE i.moderator_id = @moderatorId
             ORDER BY v.karar_tarihi DESC LIMIT 6
            """, new { moderatorId })
    };

    public async Task<UyePaneli> UyeAsync(int uyeId) => new()
    {
        Ilanlarim = await vt.ListeleAsync<IlanOzeti>("""
            SELECT ilan_id, baslik, durum, kategori_adi, kapak_gorseli, guncel_fiyat, teklif_sayisi, bitis_tarihi, red_nedeni
              FROM v_ilan_listesi WHERE satici_id = @uyeId ORDER BY olusturma_tarihi DESC
            """, new { uyeId }),
        Tekliflerim = await vt.ListeleAsync<TeklifOzeti>("""
            SELECT i.ilan_id, i.baslik, i.durum, i.kapak_gorseli, i.guncel_fiyat, i.bitis_tarihi, t.en_yuksek_teklifim
              FROM (SELECT ilan_id, max(tutar) AS en_yuksek_teklifim
                      FROM teklifler WHERE kullanici_id = @uyeId GROUP BY ilan_id) t
              JOIN v_ilan_listesi i USING (ilan_id)
             ORDER BY (i.durum = 'aktif') DESC, i.bitis_tarihi DESC
            """, new { uyeId }),
        Favorilerim = await vt.ListeleAsync<IlanOzeti>("""
            SELECT v.ilan_id, v.baslik, v.durum, v.kategori_adi, v.kapak_gorseli, v.guncel_fiyat, v.teklif_sayisi, v.bitis_tarihi
              FROM favoriler f JOIN v_ilan_listesi v USING (ilan_id)
             WHERE f.kullanici_id = @uyeId AND v.durum IN ('aktif', 'satildi', 'satilmadi')
             ORDER BY f.eklenme_tarihi DESC
            """, new { uyeId })
    };
}
