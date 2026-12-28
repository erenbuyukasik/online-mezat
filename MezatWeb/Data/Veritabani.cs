using Dapper;
using MezatWeb.Models;
using Npgsql;

namespace MezatWeb.Data;

/// <summary>Bağlantı açma ve transaction yönetimi. Depolar SQL'i bunun üzerinden çalıştırır.</summary>
public class Veritabani(NpgsqlDataSource kaynak)
{
    // Aramada büyük/küçük harf ve Türkçe karakter farkı gözetilmez: "sark" yazan "Şark"ı da bulur.
    private static string Katla(string ifade) => $"translate(lower({ifade}), 'ıçğöşüâîû', 'icgosuaiu')";

    /// <summary>Metinde @sozcukler dizisindeki bütün sözcüklerin geçmesi koşulu.</summary>
    public static string Eslesir(string metin) =>
        $"(SELECT COALESCE(bool_and(strpos({Katla(metin)}, {Katla("s")}) > 0), true) FROM unnest(@sozcukler) AS s)";

    public static string[] Sozcukler(string? ara) => ara?.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries) ?? [];

    public async Task<List<T>> ListeleAsync<T>(string sql, object? prm = null)
    {
        await using var bag = await kaynak.OpenConnectionAsync();
        return (await bag.QueryAsync<T>(sql, prm)).AsList();
    }

    public async Task<T?> TekAsync<T>(string sql, object? prm = null)
    {
        await using var bag = await kaynak.OpenConnectionAsync();
        return await bag.QuerySingleOrDefaultAsync<T>(sql, prm);
    }

    /// <summary>
    /// Yazma işlemlerini tek transaction'da yapar. İşlemi yapan kullanıcıyı
    /// app.kullanici_id ayarıyla bildirir; log trigger'ı bu değeri okur.
    /// </summary>
    public async Task<T> YazAsync<T>(int? kullaniciId, Func<NpgsqlConnection, Task<T>> islem)
    {
        await using var bag = await kaynak.OpenConnectionAsync();
        await using var tx = await bag.BeginTransactionAsync();
        await bag.ExecuteAsync("SELECT set_config('app.kullanici_id', @id, true)",
            new { id = kullaniciId?.ToString() ?? "" });
        var sonuc = await islem(bag);
        await tx.CommitAsync();
        return sonuc;
    }

    /// <summary>Prosedür çağırır. Prosedür RAISE EXCEPTION ile reddederse iletisini, yoksa null döner.</summary>
    public async Task<string?> CagirAsync(int kullaniciId, string sql, object prm)
    {
        try
        {
            await YazAsync(kullaniciId, bag => bag.ExecuteAsync(sql, prm));
            return null;
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.RaiseException)
        {
            return Bicim.IletidekiTutarlar(e.MessageText);
        }
    }
}
