using System.ComponentModel.DataAnnotations;

namespace MezatWeb.Models;

public class IlanOzeti
{
    public int IlanId { get; init; }
    public string Baslik { get; init; } = "";
    public string Durum { get; init; } = "";
    public string KategoriAdi { get; init; } = "";
    public string Satici { get; init; } = "";
    public string? KapakGorseli { get; init; }
    public decimal GuncelFiyat { get; init; }
    public int TeklifSayisi { get; init; }
    public string? RedNedeni { get; init; }
    public DateTime OlusturmaTarihi { get; init; }
    public DateTime? KararTarihi { get; init; }
    public DateTime BitisTarihi { get; init; }
}

public class SatisOzeti
{
    public int IlanId { get; init; }
    public string Baslik { get; init; } = "";
    public string KategoriAdi { get; init; } = "";
    public string? KapakGorseli { get; init; }
    public int TeklifSayisi { get; init; }
    public decimal BaslangicFiyati { get; init; }
    public decimal SatisTutari { get; init; }
    public DateTime SatisTarihi { get; init; }
}

public class AnaSayfa
{
    public required List<IlanOzeti> Canli { get; init; }
    public required List<SatisOzeti> Satislar { get; init; }
}

public class TeklifOzeti
{
    public int IlanId { get; init; }
    public string Baslik { get; init; } = "";
    public string? KapakGorseli { get; init; }
    public string Durum { get; init; } = "";
    public decimal GuncelFiyat { get; init; }
    public decimal EnYuksekTeklifim { get; init; }
    public DateTime BitisTarihi { get; init; }

    /// <summary>En yüksek teklif bu üyenin mi? Aynı tutarda iki teklif olamaz.</summary>
    public bool Lider => EnYuksekTeklifim == GuncelFiyat;
}

/// <summary>Arama sayfasının filtreleri; adres çubuğundan okunur.</summary>
public class IlanFiltresi
{
    public string? Ara { get; set; }
    public int? Kategori { get; set; }
    public string? EnAz { get; set; }
    public string? EnCok { get; set; }
    public string Durum { get; set; } = Canli;
    public string? Sirala { get; set; }
    public int Sayfa { get; set; } = 1;

    public const string Canli = "canli";

    public static readonly (string Deger, string Ad)[] Durumlar =
        [(Canli, "Canlı mezatlar"), ("biten", "Biten mezatlar")];

    // Yayında olmayan ilanları yalnızca moderatör ve admin arayabilir.
    public static readonly (string Deger, string Ad)[] YetkiliDurumlari =
        [.. Durumlar, ("beklemede", "Onay bekleyenler"), ("reddedildi", "Reddedilenler"), ("iptal", "İptal edilenler"), ("hepsi", "Bütün ilanlar")];

    public static readonly (string Deger, string Ad)[] Siralamalar =
        [("bitis", "Bitiş tarihi"), ("yeni", "En yeni"), ("ucuz", "Fiyat: düşükten yükseğe"), ("pahali", "Fiyat: yüksekten düşüğe"), ("teklif", "En çok teklif alan")];
}

public class IlanArama
{
    public required IlanFiltresi Filtre { get; init; }
    public required Sayfali<IlanOzeti> Sonuc { get; init; }
    public required List<Kategori> Kategoriler { get; init; }
}

public class IlanDetayi : IlanOzeti
{
    public const int NedenUzunlugu = 250;  // ilanlar.red_nedeni

    public string Aciklama { get; init; } = "";
    public int SaticiId { get; init; }
    public int KategoriId { get; init; }
    public int? UstKategoriId { get; init; }
    public string? UstKategori { get; init; }
    public decimal BaslangicFiyati { get; init; }
    public decimal MinArtis { get; init; }
    public bool Favori { get; init; }
    public List<string> Gorseller { get; set; } = [];
    public List<TeklifSatiri> Teklifler { get; set; } = [];

    public bool Yayinda => Durum is "aktif" or "satildi" or "satilmadi";
    public bool Suruyor => Durum == "aktif" && BitisTarihi > DateTime.UtcNow;

    // teklif_ver ve teklif_guncelle prosedürlerindeki kuralla aynıdır.
    public decimal EnAzTeklif => TeklifSayisi == 0 ? GuncelFiyat : GuncelFiyat + MinArtis;

    /// <summary>Mezatın o anki hali. Değişince açık sayfalar kendini yeniler.</summary>
    public string Surum => FormattableString.Invariant($"{Durum}-{Suruyor}-{TeklifSayisi}-{GuncelFiyat}");
}

public class TeklifSatiri
{
    public int TeklifId { get; init; }
    public int KullaniciId { get; init; }
    public string KullaniciAdi { get; init; } = "";
    public decimal Tutar { get; init; }
    public DateTime TeklifTarihi { get; init; }
}

// Kurallar ilanlar tablosundaki CHECK kısıtlarıyla uyumludur.
public class IlanFormu
{
    public const int EnFazlaGorsel = 5;
    public const int EnFazlaGun = 60;

    public int IlanId { get; set; }

    [Display(Name = "Başlık")]
    [Required(ErrorMessage = "İlana bir başlık yazın.")]
    [StringLength(120, MinimumLength = 5, ErrorMessage = "Başlık 5-120 karakter olmalı.")]
    public string Baslik { get; set; } = "";

    [Display(Name = "Kategori")]
    [Required(ErrorMessage = "Kategori seçin.")]
    public int? KategoriId { get; set; }

    [Display(Name = "Açıklama")]
    [Required(ErrorMessage = "Ürünü anlatın: durumu, yaşı, varsa kusurları.")]
    [StringLength(4000, ErrorMessage = "En fazla 4000 karakter olabilir.")]
    public string Aciklama { get; set; } = "";

    [Display(Name = "Başlangıç fiyatı (TL)")]
    [Required(ErrorMessage = "Başlangıç fiyatını yazın.")]
    [RegularExpression(Bicim.TutarDeseni, ErrorMessage = Bicim.TutarHatasi)]
    public string BaslangicFiyati { get; set; } = "";

    [Display(Name = "En az artış (TL)")]
    [Required(ErrorMessage = "Tekliflerin en az ne kadar artacağını yazın.")]
    [RegularExpression(Bicim.TutarDeseni, ErrorMessage = Bicim.TutarHatasi)]
    public string MinArtis { get; set; } = "50";

    [Display(Name = "Mezatın biteceği zaman")]
    [Required(ErrorMessage = "Bitiş tarihini ve saatini seçin.")]
    public DateTime? Bitis { get; set; }

    /// <summary>Yeni yüklenen fotoğraflar.</summary>
    public List<IFormFile> Yeni { get; set; } = [];

    /// <summary>Fotoğrafların sırası: "k2" kayıtlı 2 numaralı, "y0" yeni yüklenen ilk fotoğraf. İlki kapaktır.</summary>
    public List<string> Sira { get; set; } = [];
}
