namespace MezatWeb.Models;

/// <summary>Sayfalara bölünmüş liste.</summary>
public record Sayfali<T>(List<T> Ogeler, int Toplam, int Sayfa, int Boyut) : ISayfali
{
    public int SayfaSayisi => Math.Max(1, (Toplam + Boyut - 1) / Boyut);
}

public interface ISayfali
{
    int Toplam { get; }
    int Sayfa { get; }
    int SayfaSayisi { get; }
}
