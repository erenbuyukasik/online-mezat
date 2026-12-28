using System.Security.Claims;
using MezatWeb.Data;
using MezatWeb.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MezatWeb.Controllers;

public class HesapController(KullaniciDeposu kullanicilar) : Controller
{
    [HttpGet]
    public IActionResult Giris(string? donus) =>
        User.Identity!.IsAuthenticated ? PanelimeGit() : View(new GirisFormu { Donus = donus });

    [HttpPost]
    public async Task<IActionResult> Giris(GirisFormu form)
    {
        if (!ModelState.IsValid) return View(form);

        var k = await kullanicilar.GirisAsync(form.Kimlik.Trim(), form.Sifre);
        if (k is null)
            ModelState.AddModelError("", "Kullanıcı adı veya şifre yanlış.");
        else if (!k.Aktif)
            ModelState.AddModelError("", "Hesabınız kapatılmış. Site yöneticisine başvurun.");
        if (!ModelState.IsValid) return View(form);

        await OturumAcAsync(k!);
        return Url.IsLocalUrl(form.Donus) ? Redirect(form.Donus) : PanelimeGit(k!.RolAdi);
    }

    [HttpGet]
    public IActionResult Kayit() => User.Identity!.IsAuthenticated ? PanelimeGit() : View(new KayitFormu());

    [HttpPost]
    public async Task<IActionResult> Kayit(KayitFormu form)
    {
        if (!ModelState.IsValid) return View(form);

        var (id, doluAlan) = await kullanicilar.EkleAsync(null, form, form.Sifre, Roller.Uye);
        if (doluAlan is not null)
        {
            ModelState.DoluAlan(doluAlan);
            return View(form);
        }

        await OturumAcAsync((await kullanicilar.BulAsync(id))!);
        TempData["Mesaj"] = $"Hoş geldiniz {form.Ad.Trim()}, hesabınız açıldı.";
        return PanelimeGit(Roller.Uye);
    }

    [Authorize, HttpGet]
    public async Task<IActionResult> Profil()
    {
        var k = (await kullanicilar.BulAsync(User.KullaniciId()))!;
        return View(new ProfilFormu
        {
            Ad = k.Ad, Soyad = k.Soyad, KullaniciAdi = k.KullaniciAdi, Eposta = k.Eposta, Telefon = k.Telefon
        });
    }

    [Authorize, HttpPost]
    public async Task<IActionResult> Profil(ProfilFormu form)
    {
        var id = User.KullaniciId();
        if (ModelState.IsValid && !await kullanicilar.SifreDogruAsync(id, form.MevcutSifre))
            ModelState.AddModelError(nameof(form.MevcutSifre), "Şifreniz yanlış.");
        if (ModelState.IsValid && await kullanicilar.GuncelleAsync(id, id, form, form.YeniSifre) is { } doluAlan)
            ModelState.DoluAlan(doluAlan);
        if (!ModelState.IsValid) return View(form);

        await OturumAcAsync((await kullanicilar.BulAsync(id))!);  // menüdeki kullanıcı adı yenilensin
        TempData["Mesaj"] = "Bilgileriniz güncellendi.";
        return RedirectToAction(nameof(Profil));
    }

    [HttpPost]
    public async Task<IActionResult> Cikis()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult ErisimYok()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private RedirectToActionResult PanelimeGit(string? rol = null) =>
        RedirectToAction("Index", Roller.Paneli(rol ?? User.FindFirstValue(ClaimTypes.Role)));

    private Task OturumAcAsync(Kullanici k) => HttpContext.SignInAsync(new ClaimsPrincipal(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, k.KullaniciId.ToString()),
        new Claim(ClaimTypes.Name, k.KullaniciAdi),
        new Claim(ClaimTypes.Role, k.RolAdi)
    ], CookieAuthenticationDefaults.AuthenticationScheme)));
}
