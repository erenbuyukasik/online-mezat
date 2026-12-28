using MezatWeb.Data;
using MezatWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MezatWeb.Controllers;

[Authorize(Roles = Roller.Uye)]
public class TeklifController(TeklifDeposu teklifler) : Controller
{
    [HttpPost]
    public Task<IActionResult> Ver(int ilanId, string? tutar) => TutarlaAsync(ilanId, tutar,
        t => teklifler.VerAsync(User.KullaniciId(), ilanId, t), "Teklifiniz alındı.");

    [HttpPost]
    public Task<IActionResult> Guncelle(int id, int ilanId, string? tutar) => TutarlaAsync(ilanId, tutar,
        t => teklifler.GuncelleAsync(User.KullaniciId(), id, t), "Teklifiniz yükseltildi.");

    [HttpPost]
    public async Task<IActionResult> GeriCek(int id, int ilanId) =>
        Sonuc(ilanId, await teklifler.GeriCekAsync(User.KullaniciId(), id), "Teklifiniz geri çekildi.");

    private async Task<IActionResult> TutarlaAsync(int ilanId, string? tutar, Func<decimal, Task<string?>> islem, string mesaj) =>
        Sonuc(ilanId, Bicim.TutarOku(tutar) is { } t ? await islem(t) : Bicim.TutarHatasi, mesaj);

    private IActionResult Sonuc(int ilanId, string? hata, string mesaj)
    {
        TempData[hata is null ? "Mesaj" : "Hata"] = hata ?? mesaj;
        return RedirectToAction("Detay", "Ilan", new { id = ilanId });
    }
}
