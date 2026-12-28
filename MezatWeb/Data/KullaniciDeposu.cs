using Dapper;
using MezatWeb.Models;
using Npgsql;

namespace MezatWeb.Data;

public class KullaniciDeposu(Veritabani vt)
{
    // Kullanıcı bulunamadığında da hash doğrulanır; yanıt süresinden hesabın
    // var olup olmadığı anlaşılmasın.
    private static readonly string BosHash = BCrypt.Net.BCrypt.HashPassword("-", 11);

    /// <summary>Kullanıcı adı ya da e-posta ile giriş. Bilgiler yanlışsa null döner.</summary>
    public async Task<Kullanici?> GirisAsync(string kimlik, string sifre)
    {
        var k = await vt.TekAsync<Kullanici>("""
            SELECT k.kullanici_id, k.ad, k.soyad, k.kullanici_adi, k.sifre_hash, k.aktif, r.rol_adi
              FROM kullanicilar k JOIN roller r USING (rol_id)
             WHERE lower(k.kullanici_adi COLLATE "C") = lower(@kimlik COLLATE "C")
                OR lower(k.eposta COLLATE "C") = lower(@kimlik COLLATE "C")
            """, new { kimlik });

        var dogru = BCrypt.Net.BCrypt.Verify(sifre, k?.SifreHash ?? BosHash);
        return dogru ? k : null;
    }

    public Task<string?> AktifRolAsync(int kullaniciId) => vt.TekAsync<string>("""
        SELECT r.rol_adi FROM kullanicilar k JOIN roller r USING (rol_id)
         WHERE k.kullanici_id = @kullaniciId AND k.aktif
        """, new { kullaniciId });

    public Task<Kullanici?> BulAsync(int id) => vt.TekAsync<Kullanici>("""
        SELECT k.kullanici_id, k.ad, k.soyad, k.kullanici_adi, k.eposta, k.telefon, k.aktif, k.kayit_tarihi, r.rol_adi
          FROM kullanicilar k JOIN roller r USING (rol_id) WHERE k.kullanici_id = @id
        """, new { id });

    public async Task<bool> SifreDogruAsync(int id, string sifre) => BCrypt.Net.BCrypt.Verify(sifre,
        await vt.TekAsync<string>("SELECT sifre_hash FROM kullanicilar WHERE kullanici_id = @id", new { id }));

    public async Task<Sayfali<Kullanici>> AraAsync(KullaniciFiltresi f)
    {
        const int boyut = 20;
        var kosul = $"""
              FROM kullanicilar k JOIN roller r USING (rol_id)
             WHERE {Veritabani.Eslesir("concat_ws(' ', k.ad, k.soyad, k.kullanici_adi, k.eposta)")}
               AND (@Rol IS NULL OR r.rol_adi = @Rol)
               AND (@aktif IS NULL OR k.aktif = @aktif)
            """;
        var sayfa = Math.Clamp(f.Sayfa, 1, 100_000);
        var prm = new
        {
            sozcukler = Veritabani.Sozcukler(f.Ara), f.Rol, boyut, atla = (sayfa - 1) * boyut,
            aktif = f.Durum switch { "acik" => true, "kapali" => false, _ => (bool?)null }
        };
        return new(await vt.ListeleAsync<Kullanici>($"""
            SELECT k.kullanici_id, k.ad, k.soyad, k.kullanici_adi, k.eposta, k.telefon, k.aktif, k.kayit_tarihi, r.rol_adi,
                   (SELECT count(*) FROM ilanlar i WHERE i.satici_id = k.kullanici_id)      AS ilan_sayisi,
                   (SELECT count(*) FROM teklifler t WHERE t.kullanici_id = k.kullanici_id) AS teklif_sayisi
            {kosul} ORDER BY k.ad, k.soyad, k.kullanici_id LIMIT @boyut OFFSET @atla
            """, prm), await vt.TekAsync<int>("SELECT count(*) " + kosul, prm), sayfa, boyut);
    }

    /// <summary>Hesap açar. Kullanıcı adı ya da e-posta alınmışsa hangi alan olduğunu bildirir.</summary>
    public async Task<(int Id, string? DoluAlan)> EkleAsync(int? yapan, KullaniciBilgileri f, string sifre, string rol, bool aktif = true)
    {
        var prm = Parametreler(f, sifre);
        prm.Add("rol", rol);
        prm.Add("aktif", aktif);
        var id = 0;
        var dolu = await DoluAlanAsync(async () => id = await vt.YazAsync(yapan, bag => bag.QuerySingleAsync<int>("""
            INSERT INTO kullanicilar (rol_id, ad, soyad, kullanici_adi, eposta, sifre_hash, telefon, aktif)
            VALUES ((SELECT rol_id FROM roller WHERE rol_adi = @rol), @Ad, @Soyad, @KullaniciAdi, @Eposta, @hash, @Telefon, @aktif)
            RETURNING kullanici_id
            """, prm)));
        return (id, dolu);
    }

    /// <summary>Bilgileri günceller; şifre, rol ve durum null verilirse değişmez.</summary>
    public Task<string?> GuncelleAsync(int yapan, int id, KullaniciBilgileri f, string? sifre, string? rol = null, bool? aktif = null)
    {
        var prm = Parametreler(f, sifre);
        prm.Add("id", id);
        prm.Add("rol", rol);
        prm.Add("aktif", aktif);
        return DoluAlanAsync(() => vt.YazAsync(yapan, bag => bag.ExecuteAsync("""
            UPDATE kullanicilar
               SET ad = @Ad, soyad = @Soyad, kullanici_adi = @KullaniciAdi, eposta = @Eposta, telefon = @Telefon,
                   sifre_hash = COALESCE(@hash, sifre_hash),
                   aktif      = COALESCE(@aktif, aktif),
                   rol_id     = COALESCE((SELECT rol_id FROM roller WHERE rol_adi = @rol), rol_id)
             WHERE kullanici_id = @id
            """, prm)));
    }

    /// <summary>Hesabı siler. İlanı, teklifi ya da moderatör kararı olan hesap silinemez, false döner.</summary>
    public async Task<bool> SilAsync(int yapan, int id)
    {
        try
        {
            await vt.YazAsync(yapan, bag => bag.ExecuteAsync("DELETE FROM kullanicilar WHERE kullanici_id = @id", new { id }));
            return true;
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            return false;
        }
    }

    private static DynamicParameters Parametreler(KullaniciBilgileri f, string? sifre) => new(new
    {
        Ad = f.Ad.Trim(),
        Soyad = f.Soyad.Trim(),
        f.KullaniciAdi,
        f.Eposta,
        Telefon = string.IsNullOrWhiteSpace(f.Telefon) ? null : f.Telefon,
        hash = string.IsNullOrEmpty(sifre) ? null : BCrypt.Net.BCrypt.HashPassword(sifre, 11)
    });

    private static async Task<string?> DoluAlanAsync(Func<Task> yaz)
    {
        try
        {
            await yaz();
            return null;
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return e.ConstraintName == "uq_kullanici_eposta"
                ? nameof(KullaniciBilgileri.Eposta) : nameof(KullaniciBilgileri.KullaniciAdi);
        }
    }
}
