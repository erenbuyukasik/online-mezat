using System.Globalization;
using Dapper;
using MezatWeb.Data;
using MezatWeb.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Şifre appsettings.json'da değil, user-secrets'ta durur (veritabani/sifre-ayarla.ps1 yazar).
var baglanti = new NpgsqlConnectionStringBuilder(builder.Configuration.GetConnectionString("Mezat"));
baglanti.Password = builder.Configuration["Mezat:DbSifre"]
    ?? throw new InvalidOperationException(
        "Veritabanı şifresi ayarlanmamış. Önce veritabani\\sifre-ayarla.ps1 betiğini çalıştırın.");

DefaultTypeMap.MatchNamesWithUnderscores = true;  // guncel_fiyat -> GuncelFiyat
builder.Services.AddSingleton(NpgsqlDataSource.Create(baglanti));
builder.Services.AddSingleton<Veritabani>();
builder.Services.AddSingleton<KullaniciDeposu>();
builder.Services.AddSingleton<IlanDeposu>();
builder.Services.AddSingleton<TeklifDeposu>();
builder.Services.AddSingleton<PanelDeposu>();
builder.Services.AddSingleton<KategoriDeposu>();
builder.Services.AddSingleton<GorselDeposu>();
builder.Services.AddSingleton<RaporDeposu>();
builder.Services.AddHostedService<MezatKapatici>();

builder.Services.AddControllersWithViews(o =>
{
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    o.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
    o.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((_, _) => "Geçerli bir değer girin.");
    o.ModelBindingMessageProvider.SetValueIsInvalidAccessor(_ => "Geçerli bir değer girin.");
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Hesap/Giris";
        o.AccessDeniedPath = "/Hesap/ErisimYok";
        o.ReturnUrlParameter = "donus";
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        // Hesap kapatılırsa ya da rolü değişirse açık oturum da hemen düşer.
        o.Events.OnValidatePrincipal = async c =>
        {
            var depo = c.HttpContext.RequestServices.GetRequiredService<KullaniciDeposu>();
            var rol = await depo.AktifRolAsync(c.Principal!.KullaniciId());
            if (rol is null || !c.Principal!.IsInRole(rol))
            {
                c.RejectPrincipal();
                await c.HttpContext.SignOutAsync();
            }
        };
    });

var app = builder.Build();

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Home/Hata");
app.UseStatusCodePagesWithReExecute("/Home/Hata", "?kod={0}");

var turkce = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkce),
    SupportedCultures = [turkce],
    SupportedUICultures = [turkce]
});

// Üyelerin yüklediği fotoğraflar çalışma sırasında oluşur; MapStaticAssets yalnızca wwwroot'u bilir.
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(GorselDeposu.Klasor(app.Environment)),
    RequestPath = GorselDeposu.Adres,
    OnPrepareResponse = c => c.Context.Response.Headers.XContentTypeOptions = "nosniff"
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();

app.Run();
