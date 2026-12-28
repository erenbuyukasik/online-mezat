using System.Globalization;
using System.Text.RegularExpressions;

namespace MezatWeb.Models;

/// <summary>Sayfalarda kullanılan tarih, para ve durum biçimleri.</summary>
public static class Bicim
{
    private static readonly CultureInfo Tr = new("tr-TR");
    private static readonly TimeZoneInfo Istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    public static string Tl(this decimal tutar) =>
        tutar.ToString(tutar == decimal.Truncate(tutar) ? "N0" : "N2", Tr) + " TL";

    /// <summary>Formda yazılan tutarın biçimi: 1500 / 1.500 / 1.500,50. Nokta yalnızca binlik ayırıcıdır.</summary>
    public const string TutarDeseni = @"^\s*([0-9]{1,9}|[0-9]{1,3}(\.[0-9]{3}){1,2})(,[0-9]{1,2})?\s*$";
    public const string TutarHatasi = "Tutarı 1500 ya da 1.500,50 biçiminde yazın.";

    /// <summary>Formda yazılan tutarı okur; boş ya da hatalıysa null döner.</summary>
    public static decimal? TutarOku(string? yazi) =>
        yazi is not null && Regex.IsMatch(yazi, TutarDeseni)
            ? decimal.Parse(yazi, NumberStyles.Number, Tr) : null;

    /// <summary>Veritabanı iletisindeki tutarları Türkçe yazar: 1600.00 TL -> 1.600 TL</summary>
    public static string IletidekiTutarlar(string ileti) => Regex.Replace(ileti, @"\d+(\.\d+)? TL",
        m => decimal.Parse(m.Value[..^3], CultureInfo.InvariantCulture).Tl());

    /// <summary>Tutarı form alanında gösterilecek biçimde yazar.</summary>
    public static string TutarYaz(this decimal tutar) => tutar.ToString("0.##", Tr);

    // Veritabanı tarihleri UTC döner; ekranda ve formlarda Türkiye saati kullanılır.
    public static DateTime YereleCevir(this DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, Istanbul);

    public static DateTime UtcyeCevir(this DateTime yerel) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(yerel, DateTimeKind.Unspecified), Istanbul);

    public static string Tarih(this DateTime utc) => utc.YereleCevir().ToString("d MMMM yyyy HH:mm", Tr);

    /// <summary>Teklif verenin adını gizler: mehmet -> m***t</summary>
    public static string Gizle(string ad) => $"{ad[0]}***{ad[^1]}";

    /// <summary>Loglanan tablonun ekranda görünen adı.</summary>
    public static string Tablo(string tablo) => tablo switch
    {
        "kullanicilar" => "Kullanıcı",
        "kategoriler"  => "Kategori",
        "ilanlar"      => "İlan",
        "teklifler"    => "Teklif",
        "satislar"     => "Satış",
        _              => tablo
    };

    /// <summary>Geri sayım betiğinin (site.js) okuduğu biçim.</summary>
    public static string Iso(this DateTime utc) => utc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

    public static (string Ad, string Sinif) Durum(string durum) => durum switch
    {
        "beklemede"  => ("Onay bekliyor", "durum-bekle"),
        "aktif"      => ("Canlı", "durum-canli"),
        "satildi"    => ("Satıldı", "durum-satildi"),
        "satilmadi"  => ("Satılmadı", "durum-kapali"),
        "reddedildi" => ("Reddedildi", "durum-red"),
        "iptal"      => ("İptal edildi", "durum-red"),
        _            => (durum, "durum-kapali")
    };
}
