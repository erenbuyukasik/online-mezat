using MezatWeb.Data;
using MezatWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MezatWeb.Controllers;

[Authorize(Roles = Roller.Admin)]
public class KullaniciController(KullaniciDeposu kullanicilar) : Controller
{
    public async Task<IActionResult> Index(KullaniciFiltresi f)
    {
        ModelState.Clear();
        ViewBag.Filtre = f;
        return View(await kullanicilar.AraAsync(f));
    }

    [HttpGet]
    public IActionResult Ekle() => View("Form", new KullaniciFormu());

    [HttpPost]
    public async Task<IActionResult> Ekle(KullaniciFormu form)
    {
        if (string.IsNullOrEmpty(form.Sifre)) ModelState.AddModelError(nameof(form.Sifre), "Bir şifre belirleyin.");
        if (!Gecerli(form)) return View("Form", form);

        var (_, dolu) = await kullanicilar.EkleAsync(User.KullaniciId(), form, form.Sifre!, form.RolAdi, form.Aktif);
        return Sonuc(form, dolu, "eklendi");
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        if (await kullanicilar.BulAsync(id) is not { } k) return NotFound();
        return View("Form", new KullaniciFormu
        {
            KullaniciId = id, Ad = k.Ad, Soyad = k.Soyad, KullaniciAdi = k.KullaniciAdi,
            Eposta = k.Eposta, Telefon = k.Telefon, RolAdi = k.RolAdi, Aktif = k.Aktif
        });
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle(int id, KullaniciFormu form)
    {
        form.KullaniciId = id;
        if (await kullanicilar.BulAsync(id) is not { } k) return NotFound();
        // Admin kendi rolünü ve hesabını kapatamaz; site yöneticisiz kalmasın.
        if (id == User.KullaniciId()) (form.RolAdi, form.Aktif) = (k.RolAdi, k.Aktif);
        if (!Gecerli(form)) return View("Form", form);

        var dolu = await kullanicilar.GuncelleAsync(User.KullaniciId(), id, form, form.Sifre, form.RolAdi, form.Aktif);
        return Sonuc(form, dolu, "güncellendi");
    }

    [HttpPost]
    public async Task<IActionResult> Sil(int id)
    {
        if (id == User.KullaniciId())
            TempData["Hata"] = "Kendi hesabınızı silemezsiniz.";
        else if (await kullanicilar.SilAsync(User.KullaniciId(), id))
            TempData["Mesaj"] = "Kullanıcı silindi.";
        else
            TempData["Hata"] = "Bu kullanıcının ilanı, teklifi ya da verdiği bir karar var, silinemez. Düzenleyip hesabı kapatabilirsiniz.";
        return RedirectToAction(nameof(Index));
    }

    private bool Gecerli(KullaniciFormu form)
    {
        if (!Roller.Hepsi.Contains(form.RolAdi)) ModelState.AddModelError(nameof(form.RolAdi), "Rol seçin.");
        return ModelState.IsValid;
    }

    private IActionResult Sonuc(KullaniciFormu form, string? doluAlan, string islem)
    {
        if (doluAlan is not null)
        {
            ModelState.DoluAlan(doluAlan);
            return View("Form", form);
        }
        TempData["Mesaj"] = $"{form.Ad} {form.Soyad} {islem}.";
        return RedirectToAction(nameof(Index));
    }
}

[Authorize(Roles = Roller.Admin)]
public class KategoriController(KategoriDeposu kategoriler) : Controller
{
    public async Task<IActionResult> Index(string? ara)
    {
        ViewBag.Ara = ara;
        return View(await kategoriler.ListeAsync(ara));
    }

    [HttpGet]
    public Task<IActionResult> Ekle() => FormAsync(new KategoriFormu());

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var k = (await kategoriler.ListeAsync()).Find(k => k.KategoriId == id);
        return k is null ? NotFound() : await FormAsync(new KategoriFormu
        {
            KategoriId = id, KategoriAdi = k.KategoriAdi, UstKategoriId = k.UstKategoriId, Aciklama = k.Aciklama, Aktif = k.Aktif
        });
    }

    [HttpPost]
    public Task<IActionResult> Ekle(KategoriFormu form) => KaydetAsync(0, form);

    [HttpPost]
    public Task<IActionResult> Duzenle(int id, KategoriFormu form) => KaydetAsync(id, form);

    [HttpPost]
    public async Task<IActionResult> Sil(int id)
    {
        if (await kategoriler.SilAsync(User.KullaniciId(), id) is { } hata) TempData["Hata"] = hata;
        else TempData["Mesaj"] = "Kategori silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> KaydetAsync(int id, KategoriFormu form)
    {
        form.KategoriId = id;
        if (ModelState.IsValid && await kategoriler.KaydetAsync(User.KullaniciId(), form) is { } hata)
            ModelState.AddModelError("", hata);
        if (!ModelState.IsValid) return await FormAsync(form);

        TempData["Mesaj"] = $"{form.KategoriAdi} kategorisi kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> FormAsync(KategoriFormu form)
    {
        ViewBag.Ustler = (await kategoriler.ListeAsync())
            .Where(k => k.UstKategoriId is null && k.KategoriId != form.KategoriId).ToList();
        return View("Form", form);
    }
}
