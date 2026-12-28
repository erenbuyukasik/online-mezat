using System.ComponentModel.DataAnnotations;

namespace MezatWeb.Models;

public class Kategori
{
    public int KategoriId { get; init; }
    public int? UstKategoriId { get; init; }
    public string? UstKategori { get; init; }
    public string KategoriAdi { get; init; } = "";
    public string? Aciklama { get; init; }
    public bool Aktif { get; init; }
    public int IlanSayisi { get; init; }
    public int AltSayisi { get; init; }

    /// <summary>İlan verilebilir mi? Alt kategorisi olan kategoriler yalnızca gruplama içindir.</summary>
    public bool Secilebilir { get; init; }
}

public class KategoriFormu
{
    public int KategoriId { get; set; }

    [Display(Name = "Kategori adı")]
    [Required(ErrorMessage = "Kategori adını yazın."), StringLength(60, ErrorMessage = "En fazla 60 karakter olabilir.")]
    public string KategoriAdi { get; set; } = "";

    [Display(Name = "Üst kategori")]
    public int? UstKategoriId { get; set; }

    [Display(Name = "Açıklama (isteğe bağlı)")]
    [StringLength(250, ErrorMessage = "En fazla 250 karakter olabilir.")]
    public string? Aciklama { get; set; }

    [Display(Name = "Kullanımda")]
    public bool Aktif { get; set; } = true;
}
