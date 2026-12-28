using System.ComponentModel.DataAnnotations;

namespace MezatWeb.Models;

public class Kullanici
{
    public int KullaniciId { get; init; }
    public string Ad { get; init; } = "";
    public string Soyad { get; init; } = "";
    public string KullaniciAdi { get; init; } = "";
    public string Eposta { get; init; } = "";
    public string? Telefon { get; init; }
    public string SifreHash { get; init; } = "";
    public string RolAdi { get; init; } = "";
    public bool Aktif { get; init; }
    public DateTime KayitTarihi { get; init; }
    public int IlanSayisi { get; init; }
    public int TeklifSayisi { get; init; }
}

public class GirisFormu
{
    [Display(Name = "Kullanıcı adı veya e-posta")]
    [Required(ErrorMessage = "Kullanıcı adınızı veya e-postanızı yazın.")]
    public string Kimlik { get; set; } = "";

    [Display(Name = "Şifre"), DataType(DataType.Password)]
    [Required(ErrorMessage = "Şifrenizi yazın.")]
    public string Sifre { get; set; } = "";

    public string? Donus { get; set; }
}

// Kurallar kullanicilar tablosundaki CHECK kısıtlarıyla aynıdır.
public class KullaniciBilgileri
{
    [Required(ErrorMessage = "Adınızı yazın."), StringLength(50, ErrorMessage = "En fazla 50 karakter olabilir.")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Soyadınızı yazın."), StringLength(50, ErrorMessage = "En fazla 50 karakter olabilir.")]
    public string Soyad { get; set; } = "";

    [Display(Name = "Kullanıcı adı")]
    [Required(ErrorMessage = "Bir kullanıcı adı seçin.")]
    [RegularExpression("^[A-Za-z0-9_.]{3,30}$",
        ErrorMessage = "3-30 karakter olmalı; Türkçe karakter içermeyen harf, rakam, nokta ve alt çizgi kullanın.")]
    public string KullaniciAdi { get; set; } = "";

    [Display(Name = "E-posta")]
    [Required(ErrorMessage = "E-postanızı yazın."), StringLength(120, ErrorMessage = "En fazla 120 karakter olabilir.")]
    [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Geçerli bir e-posta yazın.")]
    public string Eposta { get; set; } = "";

    [Display(Name = "Telefon (isteğe bağlı)")]
    [RegularExpression(@"^\+?[0-9]{10,14}$", ErrorMessage = "Boşluk bırakmadan yazın, örneğin 05551234567.")]
    public string? Telefon { get; set; }
}

public class KayitFormu : KullaniciBilgileri
{
    [Display(Name = "Şifre"), DataType(DataType.Password)]
    [Required(ErrorMessage = "Bir şifre belirleyin.")]
    [StringLength(64, MinimumLength = 8, ErrorMessage = "Şifre 8-64 karakter olmalı.")]
    public string Sifre { get; set; } = "";

    [Display(Name = "Şifre (tekrar)"), DataType(DataType.Password)]
    [Required(ErrorMessage = "Şifreyi tekrar yazın.")]
    [Compare(nameof(Sifre), ErrorMessage = "Şifreler aynı değil.")]
    public string SifreTekrar { get; set; } = "";
}

/// <summary>Kullanıcının kendi bilgilerini değiştirdiği form.</summary>
public class ProfilFormu : KullaniciBilgileri
{
    [Display(Name = "Yeni şifre (değiştirmeyecekseniz boş bırakın)"), DataType(DataType.Password)]
    [StringLength(64, MinimumLength = 8, ErrorMessage = "Şifre 8-64 karakter olmalı.")]
    public string? YeniSifre { get; set; }

    [Display(Name = "Yeni şifre (tekrar)"), DataType(DataType.Password)]
    [Compare(nameof(YeniSifre), ErrorMessage = "Şifreler aynı değil.")]
    public string? YeniSifreTekrar { get; set; }

    [Display(Name = "Şu anki şifreniz"), DataType(DataType.Password)]
    [Required(ErrorMessage = "Değişiklikleri onaylamak için şu anki şifrenizi yazın.")]
    public string MevcutSifre { get; set; } = "";
}

/// <summary>Admin'in kullanıcı eklediği ve düzenlediği form.</summary>
public class KullaniciFormu : KullaniciBilgileri
{
    public int KullaniciId { get; set; }

    [Display(Name = "Rol")]
    [Required(ErrorMessage = "Rol seçin.")]
    public string RolAdi { get; set; } = Roller.Uye;

    [Display(Name = "Hesap açık")]
    public bool Aktif { get; set; } = true;

    [Display(Name = "Şifre"), DataType(DataType.Password)]
    [StringLength(64, MinimumLength = 8, ErrorMessage = "Şifre 8-64 karakter olmalı.")]
    public string? Sifre { get; set; }
}

public class KullaniciFiltresi
{
    public string? Ara { get; set; }
    public string? Rol { get; set; }
    public string? Durum { get; set; }
    public int Sayfa { get; set; } = 1;
}
