namespace MezatWeb.Models;

public class AdminOzeti
{
    public int AktifKullanici { get; init; }
    public int AktifIlan { get; init; }
    public int BekleyenIlan { get; init; }
    public int Satis { get; init; }
    public decimal Ciro { get; init; }
}

public class LogSatiri
{
    public DateTime IslemTarihi { get; init; }
    public string TabloAdi { get; init; } = "";
    public int KayitId { get; init; }
    public string Islem { get; init; } = "";
    public string? KullaniciAdi { get; init; }
}

public class AdminPaneli
{
    public required AdminOzeti Ozet { get; init; }
    public required List<Kullanici> SonKullanicilar { get; init; }
    public required List<LogSatiri> SonIslemler { get; init; }
}

public class ModeratorPaneli
{
    public required List<IlanOzeti> Bekleyenler { get; init; }
    public required List<IlanOzeti> SonKararlar { get; init; }
}

public class UyePaneli
{
    public required List<IlanOzeti> Ilanlarim { get; init; }
    public required List<TeklifOzeti> Tekliflerim { get; init; }
    public required List<IlanOzeti> Favorilerim { get; init; }
}
