using MezatWeb.Data;
using MezatWeb.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MezatWeb.Controllers;

public class IlanController(IlanDeposu ilanlar, KategoriDeposu kategoriler, GorselDeposu gorseller) : Controller
{
    private bool Yetkili => User.IsInRole(Roller.Admin) || User.IsInRole(Roller.Moderator);

    public async Task<IActionResult> Index(IlanFiltresi f)
    {
        var durumlar = Yetkili ? IlanFiltresi.YetkiliDurumlari : IlanFiltresi.Durumlar;
        if (!durumlar.Any(d => d.Deger == f.Durum)) f.Durum = IlanFiltresi.Canli;
        // Adresteki bozuk değerler hata vermez, yok sayılır.
        ModelState.Clear();

        return View(new IlanArama
        {
            Filtre = f,
            Sonuc = await ilanlar.AraAsync(f),
            Kategoriler = await kategoriler.ListeAsync()
        });
    }

    public async Task<IActionResult> Detay(int id) =>
        await GorunenAsync(id) is { } ilan ? View(ilan) : NotFound();

    /// <summary>Açık ilan sayfası birkaç saniyede bir sorar; değer değişmişse sayfayı yeniler (site.js).</summary>
    [ResponseCache(NoStore = true)]
    public async Task<IActionResult> Surum(int id) =>
        await GorunenAsync(id) is { } ilan ? Content(ilan.Surum) : NotFound();

    // Yayında olmayan ilanı yalnızca sahibi, yetkililer ve (iptal edildiyse) teklif vermiş üyeler görür.
    private async Task<IlanDetayi?> GorunenAsync(int id)
    {
        int? bakan = User.Identity!.IsAuthenticated ? User.KullaniciId() : null;
        var ilan = await ilanlar.DetayAsync(id, bakan);
        return ilan is not null && (ilan.Yayinda || Yetkili || ilan.SaticiId == bakan
            || ilan.Teklifler.Exists(t => t.KullaniciId == bakan)) ? ilan : null;
    }

    [Authorize(Roles = Roller.Yetkili), HttpPost]
    public async Task<IActionResult> Karar(int id, bool onay, string? neden)
    {
        if (neden?.Length > IlanDetayi.NedenUzunlugu) neden = neden[..IlanDetayi.NedenUzunlugu];
        if (await ilanlar.KararVerAsync(User.KullaniciId(), id, onay, neden) is { } hata)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Detay), new { id });
        }
        TempData["Mesaj"] = onay ? "İlan onaylandı ve yayına girdi." : "İlan reddedildi.";
        return User.IsInRole(Roller.Moderator)
            ? RedirectToAction("Index", "Moderator") : RedirectToAction(nameof(Detay), new { id });
    }

    [Authorize(Roles = Roller.Yetkili), HttpPost]
    public async Task<IActionResult> Iptal(int id)
    {
        var hata = await ilanlar.IptalEtAsync(User.KullaniciId(), id);
        TempData[hata is null ? "Mesaj" : "Hata"] = hata ?? "Mezat iptal edildi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [Authorize(Roles = Roller.Uye), HttpGet]
    public Task<IActionResult> Ekle() => FormAsync(new IlanFormu
    {
        Bitis = DateTime.UtcNow.AddDays(7).YereleCevir().Date.AddHours(21)
    });

    [Authorize(Roles = Roller.Uye), HttpPost]
    public async Task<IActionResult> Ekle(IlanFormu form)
    {
        if (!await DogrulaAsync(form, [])) return await FormAsync(form);

        var yollar = await GorselleriKaydetAsync(form, []);
        try
        {
            form.IlanId = await ilanlar.EkleAsync(User.KullaniciId(), form, yollar);
        }
        catch
        {
            gorseller.Sil(yollar);
            throw;
        }
        TempData["Mesaj"] = "İlanınız kaydedildi. Moderatör onayından sonra yayına girer.";
        return RedirectToAction(nameof(Detay), new { id = form.IlanId });
    }

    [Authorize(Roles = Roller.Uye), HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var ilan = await ilanlar.DetayAsync(id);
        if (ilan is null || ilan.SaticiId != User.KullaniciId()) return NotFound();
        if (ilan.Durum != "beklemede") return Duzenlenemez(id);

        return await FormAsync(new IlanFormu
        {
            IlanId = id,
            Baslik = ilan.Baslik,
            KategoriId = ilan.KategoriId,
            Aciklama = ilan.Aciklama,
            BaslangicFiyati = ilan.BaslangicFiyati.TutarYaz(),
            MinArtis = ilan.MinArtis.TutarYaz(),
            Bitis = ilan.BitisTarihi.YereleCevir(),
            Sira = [.. ilan.Gorseller.Select((_, i) => $"k{i}")]
        }, ilan);
    }

    [Authorize(Roles = Roller.Uye), HttpPost]
    public async Task<IActionResult> Duzenle(int id, IlanFormu form)
    {
        form.IlanId = id;
        var ilan = await ilanlar.DetayAsync(id);
        if (ilan is null || ilan.SaticiId != User.KullaniciId()) return NotFound();
        if (ilan.Durum != "beklemede") return Duzenlenemez(id);
        if (!await DogrulaAsync(form, ilan.Gorseller, ilan.KategoriId)) return await FormAsync(form, ilan);

        var yollar = await GorselleriKaydetAsync(form, ilan.Gorseller);
        var kaydedildi = false;
        try
        {
            kaydedildi = await ilanlar.GuncelleAsync(User.KullaniciId(), form, yollar);
        }
        finally
        {
            // Kayıt başarılıysa çıkarılan eski dosyalar, değilse yeni yazılanlar artık gereksizdir.
            gorseller.Sil(kaydedildi ? ilan.Gorseller.Except(yollar) : yollar.Except(ilan.Gorseller));
        }
        if (!kaydedildi) return Duzenlenemez(id);

        TempData["Mesaj"] = "İlanınız güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [Authorize(Roles = Roller.Uye + "," + Roller.Admin), HttpPost]
    public async Task<IActionResult> Sil(int id)
    {
        var admin = User.IsInRole(Roller.Admin);
        var ilan = await ilanlar.DetayAsync(id);
        if (ilan is null || (!admin && ilan.SaticiId != User.KullaniciId())) return NotFound();

        if (!await ilanlar.SilAsync(User.KullaniciId(), id, admin ? null : ilan.SaticiId))
        {
            TempData["Hata"] = "Teklif almış ilan silinemez.";
            return RedirectToAction(nameof(Detay), new { id });
        }
        gorseller.Sil(ilan.Gorseller);
        TempData["Mesaj"] = $"“{ilan.Baslik}” silindi.";
        return admin ? RedirectToAction(nameof(Index), new { Durum = "hepsi" }) : RedirectToAction("Index", "Uye");
    }

    [Authorize(Roles = Roller.Uye), HttpPost]
    public async Task<IActionResult> Favori(int id)
    {
        if (await ilanlar.DetayAsync(id) is not { Yayinda: true }) return NotFound();
        TempData["Mesaj"] = await ilanlar.FavoriDegistirAsync(User.KullaniciId(), id)
            ? "İlan favorilerinize eklendi." : "İlan favorilerinizden çıkarıldı.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    private RedirectToActionResult Duzenlenemez(int id)
    {
        TempData["Hata"] = "Yalnızca onay bekleyen ilanlar düzenlenebilir.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    private async Task<IActionResult> FormAsync(IlanFormu form, IlanDetayi? ilan = null)
    {
        ViewBag.Kategoriler = (await kategoriler.ListeAsync())
            .Where(k => k.Secilebilir || k.KategoriId == ilan?.KategoriId).ToList();
        ViewBag.Kayitli = ilan?.Gorseller ?? [];
        return View("Form", form);
    }

    /// <summary>Alan kurallarının dışında kalan denetimler: tutar, tarih, kategori ve fotoğraflar.</summary>
    private async Task<bool> DogrulaAsync(IlanFormu f, List<string> kayitli, int? eskiKategori = null)
    {
        foreach (var (alan, yazi) in new[] { (nameof(f.BaslangicFiyati), f.BaslangicFiyati), (nameof(f.MinArtis), f.MinArtis) })
            if (Bicim.TutarOku(yazi) is < 1)
                ModelState.AddModelError(alan, "En az 1 TL olmalı.");

        if (f.Bitis is { } bitis)
        {
            var simdi = DateTime.UtcNow.YereleCevir();
            if (bitis < simdi.AddDays(1) || bitis > simdi.AddDays(IlanFormu.EnFazlaGun))
                ModelState.AddModelError(nameof(f.Bitis), $"Mezat en erken yarın, en geç {IlanFormu.EnFazlaGun} gün sonra bitebilir.");
        }

        if (f.KategoriId is { } kategori && kategori != eskiKategori
            && !(await kategoriler.ListeAsync()).Exists(k => k.KategoriId == kategori && k.Secilebilir))
            ModelState.AddModelError(nameof(f.KategoriId), "Listeden bir kategori seçin.");

        var adet = SiraliGorseller(f, kayitli).Count();
        if (adet is 0 or > IlanFormu.EnFazlaGorsel)
            ModelState.AddModelError(nameof(f.Yeni), $"En az 1, en çok {IlanFormu.EnFazlaGorsel} fotoğraf ekleyin.");
        foreach (var dosya in f.Yeni)
        {
            if (dosya.Length > GorselDeposu.EnFazlaBayt)
                ModelState.AddModelError(nameof(f.Yeni), $"{dosya.FileName} 5 MB'tan büyük.");
            else if (await GorselDeposu.UzantiAsync(dosya) is null)
                ModelState.AddModelError(nameof(f.Yeni), $"{dosya.FileName} açılamadı. JPG, PNG ya da WebP seçin.");
        }

        if (!ModelState.IsValid && f.Yeni.Count > 0 && ModelState[nameof(f.Yeni)] is not { Errors.Count: > 0 })
            ModelState.AddModelError(nameof(f.Yeni), "Yeni eklediğiniz fotoğrafları yeniden seçin.");
        return ModelState.IsValid;
    }

    /// <summary>Formdaki sıraya göre fotoğraflar: kayıtlı olanın yolu ya da yeni yüklenen dosya.</summary>
    private static IEnumerable<(string? Yol, IFormFile? Dosya)> SiraliGorseller(IlanFormu f, List<string> kayitli)
    {
        var yeni = f.Yeni.Select((_, i) => $"y{i}");
        foreach (var s in f.Sira.Concat(yeni).Distinct())
        {
            if (s is not [var tur, .. var no] || !int.TryParse(no, out var i) || i < 0) continue;
            if (tur == 'k' && i < kayitli.Count) yield return (kayitli[i], null);
            if (tur == 'y' && i < f.Yeni.Count) yield return (null, f.Yeni[i]);
        }
    }

    private async Task<List<string>> GorselleriKaydetAsync(IlanFormu f, List<string> kayitli)
    {
        var yollar = new List<string>();
        foreach (var (yol, dosya) in SiraliGorseller(f, kayitli))
            yollar.Add(yol ?? await gorseller.KaydetAsync(dosya!));
        return yollar;
    }
}
