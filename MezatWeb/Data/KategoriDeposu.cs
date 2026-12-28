using Dapper;
using MezatWeb.Models;
using Npgsql;

namespace MezatWeb.Data;

public class KategoriDeposu(Veritabani vt)
{
    /// <summary>Kategoriler; alt kategoriler üstlerinin hemen ardından gelir.</summary>
    public Task<List<Kategori>> ListeAsync(string? ara = null) => vt.ListeleAsync<Kategori>($"""
        SELECT k.kategori_id, k.ust_kategori_id, u.kategori_adi AS ust_kategori, k.kategori_adi, k.aciklama, k.aktif,
               (SELECT count(*) FROM ilanlar i WHERE i.kategori_id = k.kategori_id)         AS ilan_sayisi,
               (SELECT count(*) FROM kategoriler a WHERE a.ust_kategori_id = k.kategori_id) AS alt_sayisi,
               k.aktif AND COALESCE(u.aktif, true)
                   AND NOT EXISTS (SELECT 1 FROM kategoriler a WHERE a.ust_kategori_id = k.kategori_id) AS secilebilir
          FROM kategoriler k LEFT JOIN kategoriler u ON u.kategori_id = k.ust_kategori_id
         WHERE {Veritabani.Eslesir("concat_ws(' ', k.kategori_adi, u.kategori_adi, k.aciklama)")}
         ORDER BY COALESCE(u.kategori_adi, k.kategori_adi), k.ust_kategori_id IS NOT NULL, k.kategori_adi
        """, new { sozcukler = Veritabani.Sozcukler(ara) });

    /// <summary>Ekler ya da günceller. Kaydedilemezse nedenini döner.</summary>
    public async Task<string?> KaydetAsync(int yapan, KategoriFormu f)
    {
        var liste = await ListeAsync();
        if (f.UstKategoriId is int ust)
        {
            if (ust == f.KategoriId || liste.Find(k => k.KategoriId == ust) is not { UstKategoriId: null })
                return "Üst kategori olarak bir ana kategori seçin.";
            if (liste.Exists(k => k.UstKategoriId == f.KategoriId))
                return "Alt kategorileri olan bir kategori başka bir kategorinin altına taşınamaz.";
        }

        var prm = new
        {
            f.KategoriId, f.UstKategoriId, KategoriAdi = f.KategoriAdi.Trim(), f.Aktif,
            Aciklama = string.IsNullOrWhiteSpace(f.Aciklama) ? null : f.Aciklama.Trim()
        };
        try
        {
            var satir = await vt.YazAsync(yapan, bag => bag.ExecuteAsync(f.KategoriId == 0
                ? """
                  INSERT INTO kategoriler (ust_kategori_id, kategori_adi, aciklama, aktif)
                  VALUES (@UstKategoriId, @KategoriAdi, @Aciklama, @Aktif)
                  """
                : """
                  UPDATE kategoriler
                     SET ust_kategori_id = @UstKategoriId, kategori_adi = @KategoriAdi, aciklama = @Aciklama, aktif = @Aktif
                   WHERE kategori_id = @KategoriId
                  """, prm));
            return satir == 1 ? null : "Kategori bulunamadı.";
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return "Bu adda bir kategori zaten var.";
        }
    }

    public async Task<string?> SilAsync(int yapan, int id)
    {
        try
        {
            var satir = await vt.YazAsync(yapan, bag =>
                bag.ExecuteAsync("DELETE FROM kategoriler WHERE kategori_id = @id", new { id }));
            return satir == 1 ? null : "Kategori bulunamadı.";
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            return "Bu kategoride ilan ya da alt kategori var, silinemez. Kullanımdan kaldırabilirsiniz.";
        }
    }
}
