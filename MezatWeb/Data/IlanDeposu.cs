using Dapper;
using MezatWeb.Models;
using Npgsql;

namespace MezatWeb.Data;

public class IlanDeposu(Veritabani vt)
{
    public Task<List<IlanOzeti>> CanliMezatlarAsync() => vt.ListeleAsync<IlanOzeti>("""
        SELECT ilan_id, baslik, durum, kategori_adi, satici, kapak_gorseli, guncel_fiyat, teklif_sayisi, bitis_tarihi
          FROM v_ilan_listesi
         WHERE durum = 'aktif' AND bitis_tarihi > now()
         ORDER BY bitis_tarihi
        """);

    public Task<List<SatisOzeti>> SonSatislarAsync(int adet) => vt.ListeleAsync<SatisOzeti>("""
        SELECT s.ilan_id, s.baslik, v.kategori_adi, v.kapak_gorseli, v.teklif_sayisi,
               s.baslangic_fiyati, s.satis_tutari, s.satis_tarihi
          FROM v_satis_detay s JOIN v_ilan_listesi v USING (ilan_id)
         ORDER BY s.satis_tarihi DESC LIMIT @adet
        """, new { adet });

    public async Task<Sayfali<IlanOzeti>> AraAsync(IlanFiltresi f)
    {
        const int boyut = 12;
        var kosul = $"""
              FROM v_ilan_listesi
             WHERE {Veritabani.Eslesir("concat_ws(' ', baslik, aciklama, kategori_adi)")}
               AND (@Kategori IS NULL OR @Kategori IN (kategori_id, ust_kategori_id))
               AND (@enAz IS NULL OR guncel_fiyat >= @enAz)
               AND (@enCok IS NULL OR guncel_fiyat <= @enCok)
               AND CASE @Durum
                       WHEN 'canli' THEN durum = 'aktif' AND bitis_tarihi > now()
                       WHEN 'biten' THEN durum IN ('satildi', 'satilmadi') OR (durum = 'aktif' AND bitis_tarihi <= now())
                       WHEN 'hepsi' THEN true
                       ELSE durum = @Durum
                   END
            """;
        var sirala = f.Sirala switch
        {
            "yeni"   => "olusturma_tarihi DESC",
            "ucuz"   => "guncel_fiyat",
            "pahali" => "guncel_fiyat DESC",
            "teklif" => "teklif_sayisi DESC",
            _        => f.Durum == IlanFiltresi.Canli ? "bitis_tarihi" : "bitis_tarihi DESC"
        };
        var sayfa = Math.Clamp(f.Sayfa, 1, 100_000);
        var prm = new
        {
            sozcukler = Veritabani.Sozcukler(f.Ara), f.Kategori, f.Durum,
            enAz = Bicim.TutarOku(f.EnAz), enCok = Bicim.TutarOku(f.EnCok), boyut, atla = (sayfa - 1) * boyut
        };
        return new(await vt.ListeleAsync<IlanOzeti>($"""
            SELECT ilan_id, baslik, durum, kategori_adi, satici, kapak_gorseli, guncel_fiyat, teklif_sayisi, bitis_tarihi
            {kosul} ORDER BY {sirala}, ilan_id LIMIT @boyut OFFSET @atla
            """, prm), await vt.TekAsync<int>("SELECT count(*) " + kosul, prm), sayfa, boyut);
    }

    public async Task<IlanDetayi?> DetayAsync(int id, int? bakan = null)
    {
        var ilan = await vt.TekAsync<IlanDetayi>("""
            SELECT v.*, u.kategori_adi AS ust_kategori,
                   EXISTS (SELECT 1 FROM favoriler f WHERE f.ilan_id = v.ilan_id AND f.kullanici_id = @bakan) AS favori
              FROM v_ilan_listesi v LEFT JOIN kategoriler u ON u.kategori_id = v.ust_kategori_id
             WHERE v.ilan_id = @id
            """, new { id, bakan });
        if (ilan is null) return null;

        ilan.Gorseller = await vt.ListeleAsync<string>(
            "SELECT dosya_yolu FROM ilan_gorselleri WHERE ilan_id = @id ORDER BY sira_no", new { id });
        ilan.Teklifler = await vt.ListeleAsync<TeklifSatiri>("""
            SELECT t.teklif_id, t.kullanici_id, k.kullanici_adi, t.tutar, t.teklif_tarihi
              FROM teklifler t JOIN kullanicilar k USING (kullanici_id)
             WHERE t.ilan_id = @id ORDER BY t.tutar DESC
            """, new { id });
        return ilan;
    }

    public Task<int> EkleAsync(int saticiId, IlanFormu f, List<string> gorseller) => vt.YazAsync(saticiId, async bag =>
    {
        var id = await bag.QuerySingleAsync<int>("""
            INSERT INTO ilanlar (satici_id, kategori_id, baslik, aciklama, baslangic_fiyati, min_artis, bitis_tarihi)
            VALUES (@saticiId, @KategoriId, @Baslik, @Aciklama, @fiyat, @artis, @bitis) RETURNING ilan_id
            """, Parametreler(saticiId, f));
        await GorselleriYazAsync(bag, id, gorseller);
        return id;
    });

    /// <summary>Üyenin onay bekleyen ilanını günceller. İlan bu arada karara bağlandıysa false döner.</summary>
    public Task<bool> GuncelleAsync(int saticiId, IlanFormu f, List<string> gorseller) => vt.YazAsync(saticiId, async bag =>
    {
        var satir = await bag.ExecuteAsync("""
            UPDATE ilanlar
               SET kategori_id = @KategoriId, baslik = @Baslik, aciklama = @Aciklama,
                   baslangic_fiyati = @fiyat, min_artis = @artis, bitis_tarihi = @bitis
             WHERE ilan_id = @IlanId AND satici_id = @saticiId AND durum = 'beklemede'
            """, Parametreler(saticiId, f));
        if (satir == 0) return false;

        await bag.ExecuteAsync("DELETE FROM ilan_gorselleri WHERE ilan_id = @IlanId", new { f.IlanId });
        await GorselleriYazAsync(bag, f.IlanId, gorseller);
        return true;
    });

    /// <summary>Teklif almamış ilanı siler. saticiId null ise (admin) sahibine bakılmaz.</summary>
    public async Task<bool> SilAsync(int yapan, int id, int? saticiId)
    {
        try
        {
            return await vt.YazAsync(yapan, bag => bag.ExecuteAsync("""
                DELETE FROM ilanlar WHERE ilan_id = @id AND (@saticiId IS NULL OR satici_id = @saticiId)
                """, new { id, saticiId })) == 1;
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            return false;
        }
    }

    /// <summary>İlan favorilerdeyse çıkarır, değilse ekler. Eklendiyse true döner.</summary>
    public Task<bool> FavoriDegistirAsync(int uyeId, int id) => vt.YazAsync(uyeId, async bag =>
    {
        var prm = new { uyeId, id };
        if (await bag.ExecuteAsync("DELETE FROM favoriler WHERE kullanici_id = @uyeId AND ilan_id = @id", prm) == 1)
            return false;
        await bag.ExecuteAsync(
            "INSERT INTO favoriler (kullanici_id, ilan_id) VALUES (@uyeId, @id) ON CONFLICT DO NOTHING", prm);
        return true;
    });

    /// <summary>Moderatör kararı. Reddedilirse prosedürün iletisini, yoksa null döner.</summary>
    public Task<string?> KararVerAsync(int yapan, int id, bool onay, string? neden) =>
        vt.CagirAsync(yapan, "CALL ilan_karar_ver(@id, @yapan, @onay, @neden)", new { id, yapan, onay, neden });

    public Task<string?> IptalEtAsync(int yapan, int id) =>
        vt.CagirAsync(yapan, "CALL ilan_iptal_et(@id, @yapan)", new { id, yapan });

    private static object Parametreler(int saticiId, IlanFormu f) => new
    {
        saticiId, f.IlanId, f.KategoriId,
        Baslik = f.Baslik.Trim(),
        Aciklama = f.Aciklama.Trim(),
        fiyat = Bicim.TutarOku(f.BaslangicFiyati),
        artis = Bicim.TutarOku(f.MinArtis),
        bitis = f.Bitis!.Value.UtcyeCevir()
    };

    private static Task GorselleriYazAsync(NpgsqlConnection bag, int id, List<string> yollar) => bag.ExecuteAsync("""
        INSERT INTO ilan_gorselleri (ilan_id, sira_no, dosya_yolu)
        SELECT @id, sira, yol FROM unnest(@yollar) WITH ORDINALITY AS t (yol, sira)
        """, new { id, yollar = yollar.ToArray() });
}
