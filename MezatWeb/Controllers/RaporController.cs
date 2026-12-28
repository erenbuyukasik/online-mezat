using System.Text;
using MezatWeb.Data;
using MezatWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MezatWeb.Controllers;

[Authorize(Roles = Roller.Admin)]
public class RaporController(RaporDeposu raporlar) : Controller
{
    public async Task<IActionResult> Index() => View(await raporlar.SayfaAsync());

    public async Task<IActionResult> Aylik() => Csv("aylik-satislar", ["Ay", "Satış", "Ciro (TL)"],
        (await raporlar.ButunAylarAsync()).Select(a => new object?[] { a.Ay.ToString("yyyy-MM"), a.SatisSayisi, a.ToplamCiro }));

    public async Task<IActionResult> Kategori() => Csv("kategoriye-gore-satislar",
        ["Üst kategori", "Kategori", "İlan", "Satış", "Ciro (TL)", "Ortalama satış (TL)"],
        (await raporlar.KategorilerAsync()).Select(k => new object?[]
            { k.UstKategori, k.KategoriAdi, k.IlanSayisi, k.SatisSayisi, k.ToplamCiro, k.OrtalamaSatis }));

    public async Task<IActionResult> Teklif() => Csv("en-cok-teklif-alan-ilanlar",
        ["İlan no", "İlan", "Kategori", "Durum", "Teklif", "Teklif veren", "Başlangıç fiyatı (TL)", "Güncel fiyat (TL)", "Artış (%)"],
        (await raporlar.CokTeklifAlanlarAsync()).Select(t => new object?[]
            { t.IlanId, t.Baslik, t.KategoriAdi, Bicim.Durum(t.Durum).Ad, t.TeklifSayisi, t.TeklifVerenSayisi, t.BaslangicFiyati, t.GuncelFiyat, t.ArtisYuzdesi }));

    /// <summary>Türkçe Excel'in doğrudan açtığı biçim: noktalı virgül, ondalık virgül ve UTF-8 işareti.</summary>
    private FileContentResult Csv(string ad, string[] basliklar, IEnumerable<object?[]> satirlar)
    {
        var metin = new StringBuilder();
        foreach (var satir in satirlar.Prepend(basliklar))
            metin.AppendJoin(';', satir.Select(Hucre)).Append("\r\n");
        return File([.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(metin.ToString())], "text/csv; charset=utf-8", $"{ad}.csv");
    }

    private static string Hucre(object? deger)
    {
        if (deger is not string s) return $"{deger}";
        // Üyenin yazdığı başlık Excel'de formül olarak çalışmasın.
        if (s is ['=' or '+' or '-' or '@' or '\t' or '\r', ..]) s = "'" + s;
        return s.AsSpan().ContainsAny(";\"\r\n") ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
    }
}
