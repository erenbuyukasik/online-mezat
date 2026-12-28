namespace MezatWeb.Data;

/// <summary>
/// Teklif işlemleri. Kurallar (en az artış, süre, sahiplik) veritabanındaki
/// prosedürlerdedir; kural bozulursa prosedürün iletisi, yoksa null döner.
/// </summary>
public class TeklifDeposu(Veritabani vt)
{
    public Task<string?> VerAsync(int uyeId, int ilanId, decimal tutar) =>
        vt.CagirAsync(uyeId, "CALL teklif_ver(@ilanId, @uyeId, @tutar, NULL)", new { ilanId, uyeId, tutar });

    public Task<string?> GuncelleAsync(int uyeId, int teklifId, decimal tutar) =>
        vt.CagirAsync(uyeId, "CALL teklif_guncelle(@teklifId, @uyeId, @tutar)", new { teklifId, uyeId, tutar });

    public Task<string?> GeriCekAsync(int uyeId, int teklifId) =>
        vt.CagirAsync(uyeId, "CALL teklif_geri_cek(@teklifId, @uyeId)", new { teklifId, uyeId });
}
