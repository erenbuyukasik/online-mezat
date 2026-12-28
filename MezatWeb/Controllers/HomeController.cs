using MezatWeb.Data;
using MezatWeb.Models;
using Microsoft.AspNetCore.Mvc;

namespace MezatWeb.Controllers;

public class HomeController(IlanDeposu ilanlar) : Controller
{
    public async Task<IActionResult> Index() => View(new AnaSayfa
    {
        Canli = await ilanlar.CanliMezatlarAsync(),
        Satislar = await ilanlar.SonSatislarAsync(8)
    });

    public IActionResult Kaynaklar() => View(FotografKaynaklari.Hepsi);

    [IgnoreAntiforgeryToken]
    [ResponseCache(NoStore = true)]
    public IActionResult Hata(int? kod) => View(kod);
}
