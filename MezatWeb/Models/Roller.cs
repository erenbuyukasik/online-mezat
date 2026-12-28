using System.Security.Claims;

namespace MezatWeb.Models;

/// <summary>roller tablosundaki adlar.</summary>
public static class Roller
{
    public const string Admin = "Admin";
    public const string Moderator = "Moderatör";
    public const string Uye = "Üye";
    public const string Yetkili = Admin + "," + Moderator;
    public static readonly string[] Hepsi = [Uye, Moderator, Admin];

    public static int KullaniciId(this ClaimsPrincipal k) =>
        int.Parse(k.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Rolün panelini açan controller.</summary>
    public static string Paneli(string? rol) => rol switch
    {
        Admin => "Admin",
        Moderator => "Moderator",
        _ => "Uye"
    };
}
