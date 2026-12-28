namespace MezatWeb.Models;

public class RaporSayfasi
{
    public required RaporOzeti Ozet { get; init; }
    public required List<AylikSatis> Aylar { get; init; }
    public required List<KategoriSatisi> Kategoriler { get; init; }
    public required List<CokTeklifAlan> CokTeklifAlanlar { get; init; }
}

public class RaporOzeti
{
    public decimal Ciro { get; init; }
    public int Satis { get; init; }
    public decimal Ortalama { get; init; }
    public int Biten { get; init; }  // satılan ve satılmayan mezatlar
    public int SatisOrani => Biten == 0 ? 0 : (int)Math.Round(100m * Satis / Biten);
}

public class AylikSatis
{
    public DateTime Ay { get; init; }
    public int SatisSayisi { get; init; }
    public decimal ToplamCiro { get; init; }
}

public class KategoriSatisi
{
    public string? UstKategori { get; init; }
    public string KategoriAdi { get; init; } = "";
    public int IlanSayisi { get; init; }
    public int SatisSayisi { get; init; }
    public decimal ToplamCiro { get; init; }
    public decimal OrtalamaSatis { get; init; }
}

public class CokTeklifAlan
{
    public int IlanId { get; init; }
    public string Baslik { get; init; } = "";
    public string KategoriAdi { get; init; } = "";
    public string Durum { get; init; } = "";
    public int TeklifSayisi { get; init; }
    public int TeklifVerenSayisi { get; init; }
    public decimal BaslangicFiyati { get; init; }
    public decimal GuncelFiyat { get; init; }
    public decimal ArtisYuzdesi { get; init; }
}

/// <summary>Sütun grafiğinin dikey ekseni: en büyük değeri kapsayan yuvarlak basamaklar.</summary>
public class Eksen
{
    public decimal[] Basamaklar { get; }
    public decimal Tepe => Basamaklar[^1];
    private readonly decimal adim;

    public Eksen(decimal enBuyuk)
    {
        adim = 1;
        // 1, 2, 5, 10, 20, 50... içinden en çok beş basamak veren ilk adım.
        for (var i = 0; adim * 5 < enBuyuk; i++) adim *= i % 3 == 1 ? 2.5m : 2;
        Basamaklar = [.. Enumerable.Range(0, (int)Math.Max(1, Math.Ceiling(enBuyuk / adim)) + 1).Select(n => n * adim)];
    }

    public string Yaz(decimal deger) => deger == 0 ? "0"
        : adim >= 1_000_000 ? $"{deger / 1_000_000:0.#} mn"
        : adim >= 1_000 ? $"{deger / 1_000:0.#} bin" : $"{deger:N0}";
}
