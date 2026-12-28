namespace MezatWeb.Data;

/// <summary>Üyelerin yüklediği fotoğrafları diske yazar. Tabloda yalnızca dosya yolu durur.</summary>
public class GorselDeposu(IWebHostEnvironment ortam)
{
    public const string Adres = "/yuklenen";
    public const int EnFazlaBayt = 5 * 1024 * 1024;

    private readonly string klasor = Klasor(ortam);

    public static string Klasor(IWebHostEnvironment ortam) =>
        Directory.CreateDirectory(Path.Combine(ortam.ContentRootPath, "yuklenen")).FullName;

    /// <summary>Dosya gerçekten desteklenen bir resimse uzantısını, değilse null döner.</summary>
    public static async Task<string?> UzantiAsync(IFormFile dosya)
    {
        // Dosya adına ve tarayıcının bildirdiği türe güvenilmez, içeriğin ilk baytlarına bakılır.
        var bas = new byte[12];
        await using var akis = dosya.OpenReadStream();
        if (await akis.ReadAtLeastAsync(bas, bas.Length, throwOnEndOfStream: false) < bas.Length) return null;

        if (bas.AsSpan().StartsWith((byte[])[0xFF, 0xD8, 0xFF])) return ".jpg";
        if (bas.AsSpan().StartsWith((byte[])[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return ".png";
        if (bas.AsSpan(0, 4).SequenceEqual("RIFF"u8) && bas.AsSpan(8, 4).SequenceEqual("WEBP"u8)) return ".webp";
        return null;
    }

    public async Task<string> KaydetAsync(IFormFile dosya)
    {
        var ad = Guid.NewGuid().ToString("N") + await UzantiAsync(dosya);
        await using var hedef = File.Create(Path.Combine(klasor, ad));
        await dosya.CopyToAsync(hedef);
        return $"{Adres}/{ad}";
    }

    /// <summary>Yüklenmiş dosyaları siler. Örnek ilanların site içindeki görsellerine dokunmaz.</summary>
    public void Sil(IEnumerable<string> yollar)
    {
        foreach (var yol in yollar.Where(y => y.StartsWith(Adres + "/")))
            File.Delete(Path.Combine(klasor, Path.GetFileName(yol)));
    }
}
