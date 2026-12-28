using MezatWeb.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace MezatWeb.Controllers;

public static class ModelStateEkleri
{
    /// <summary>Başka hesapta kullanılan e-posta ya da kullanıcı adı için hata ekler.</summary>
    public static void DoluAlan(this ModelStateDictionary durum, string alan) =>
        durum.AddModelError(alan, alan == nameof(KullaniciBilgileri.Eposta)
            ? "Bu e-postayla açılmış bir hesap var." : "Bu kullanıcı adı alınmış.");
}
