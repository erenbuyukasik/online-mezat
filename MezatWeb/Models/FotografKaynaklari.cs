namespace MezatWeb.Models;

public record FotografKaynagi(string Kullanim, string Dosya, string Eser, string Sahibi, string Lisans, string LisansAdresi, string Adres);

// Örnek ilanların fotoğrafları serbest lisanslıdır; lisanslar sahibinin adının gösterilmesini ister.
public static class FotografKaynaklari
{
    public static readonly FotografKaynagi[] Hepsi =
    [
        new("Seiko 5 otomatik kol saati", "/img/ornek/ilan-1.webp", "Vintage Seiko 5 Men's Automatic (Self-Winding) Wristwatch, Day-Date, Made In Japan (15871131175)", "Joe Haupt", "CC BY-SA 2.0", "https://creativecommons.org/licenses/by-sa/2.0/",
            "https://commons.wikimedia.org/wiki/File:Vintage_Seiko_5_Men%27s_Automatic_(Self-Winding)_Wristwatch,_Day-Date,_Made_In_Japan_(15871131175).jpg"),
        new("ThinkPad X220 dizüstü", "/img/ornek/ilan-2.webp", "ThinkPad X200 (6461588275)", "Robert (Zoetermeer)", "CC BY 2.0", "https://creativecommons.org/licenses/by/2.0/",
            "https://commons.wikimedia.org/wiki/File:ThinkPad_X200_(6461588275).jpg"),
        new("Barış Manço 2023 plak", "/img/ornek/ilan-3.webp", "12in-Vinyl-LP-Record-Angle", "Evan-Amos", "Kamu malı", "",
            "https://commons.wikimedia.org/wiki/File:12in-Vinyl-LP-Record-Angle.jpg"),
        new("Yağlı boya Boğaz manzarası", "/img/ornek/ilan-4.webp", "Aivazovsky - View of Constantinople and the Bosphorus", "Ivan Aivazovsky", "Kamu malı", "",
            "https://commons.wikimedia.org/wiki/File:Aivazovsky_-_View_of_Constantinople_and_the_Bosphorus.jpg"),
        new("Cumhuriyet dönemi pul seti", "/img/ornek/ilan-5.webp", "Pul - 1939-1940 Atatürk'ün Ölümünün 1.Yıldönümü", "Meraklı bir zat", "Kamu malı", "",
            "https://commons.wikimedia.org/wiki/File:Pul_-_1939-1940_Atat%C3%BCrk%27%C3%BCn_%C3%96l%C3%BCm%C3%BCn%C3%BCn_1.Y%C4%B1ld%C3%B6n%C3%BCm%C3%BC.png"),
        new("Ceviz çalışma masası", "/img/ornek/ilan-6.webp", "Antique writing desk (24043198652)", "Thomas Quine", "CC BY 2.0", "https://creativecommons.org/licenses/by/2.0/",
            "https://commons.wikimedia.org/wiki/File:Antique_writing_desk_(24043198652).jpg"),
        new("Pioneer SX-450 amfi", "/img/ornek/ilan-7.webp", "Illuminated display of Pioneer SX-450", "Kotivalo", "CC BY-SA 4.0", "https://creativecommons.org/licenses/by-sa/4.0/",
            "https://commons.wikimedia.org/wiki/File:Illuminated_display_of_Pioneer_SX-450.jpg"),
        new("Bakır semaver", "/img/ornek/ilan-8.webp", "Kars museo etnologico, samovar in metallo, xix secolo 01", "Francesco Bini", "CC BY-SA 4.0", "https://creativecommons.org/licenses/by-sa/4.0/",
            "https://commons.wikimedia.org/wiki/File:Kars_museo_etnologico,_samovar_in_metallo,_xix_secolo_01.jpg"),
        new("iPhone 13 128 GB", "/img/ornek/ilan-9.webp", "IPhone 13 for Tora (52641558635)", "Tatsuo Yamashita", "CC BY 2.0", "https://creativecommons.org/licenses/by/2.0/",
            "https://commons.wikimedia.org/wiki/File:IPhone_13_for_Tora_(52641558635).jpg"),
        new("Serkisof cep saati", "/img/ornek/ilan-10.webp", "Soviet pocket watch", "Orlovic", "CC BY-SA 3.0", "https://creativecommons.org/licenses/by-sa/3.0/",
            "https://commons.wikimedia.org/wiki/File:Soviet_pocket_watch.JPG"),
        new("Marshall Emberton hoparlör", "/img/ornek/ilan-11.webp", "IMG_4122", "pockethifi", "CC BY 2.0", "https://creativecommons.org/licenses/by/2.0/",
            "https://www.flickr.com/photos/31667440@N04/50231768776"),
        new("Suluboya İstanbul silueti", "/img/ornek/ilan-12.webp", "Bosphore, Watercolour, 21,5cm X 33 cm, Not signed, Private collection", "Carloalbani", "CC BY-SA 4.0", "https://creativecommons.org/licenses/by-sa/4.0/",
            "https://commons.wikimedia.org/wiki/File:Bosphore,_Watercolour,_21,5cm_X_33_cm,_Not_signed,_Private_collection.jpg"),
        new("Döküm tencere seti", "/img/ornek/ilan-13.webp", "Loewy", "Guy Goemans", "CC BY-SA 4.0", "https://creativecommons.org/licenses/by-sa/4.0/",
            "https://commons.wikimedia.org/wiki/File:Loewy.jpg"),
        new("Mekanik klavye", "/img/ornek/ilan-14.webp", "Keychron K8 Non-Backlight Wireless Mechanical Keyboard mit Cherry Profile Double - Shot PBT Full Set Keycaps - Camel", "Triple-green", "CC BY 2.0", "https://creativecommons.org/licenses/by/2.0/",
            "https://www.flickr.com/photos/66451944@N03/52793706760"),
        new("Zeki Müren plak koleksiyonu", "/img/ornek/ilan-15.webp", "File These 45s! (15859785848)", "cogdogblog", "CC BY 2.0", "https://creativecommons.org/licenses/by/2.0/",
            "https://commons.wikimedia.org/wiki/File:File_These_45s!_(15859785848).jpg"),
        new("Eski sikke", "/img/ornek/ilan-16.webp", "Turski novac", "Bilinmiyor", "CC BY-SA 3.0", "https://creativecommons.org/licenses/by-sa/3.0/",
            "https://commons.wikimedia.org/wiki/File:Turski_novac.jpg"),
        new("Tokmak (giriş ve ana sayfa)", "/img/tokmak.webp", "Courtroom Gavel - Judge - Court Hearing", "weiss_paarz_photos", "CC BY-SA 2.0", "https://creativecommons.org/licenses/by-sa/2.0/",
            "https://www.flickr.com/photos/141290938@N03/27256508896"),
        new("Boğaz tablosu (kayıt sayfası)", "/img/kayit.webp", "Ivan Constantinovich Aivazovsky - Constantinople (detail)", "Ivan Aivazovsky", "Kamu malı", "",
            "https://commons.wikimedia.org/wiki/File:Ivan_Constantinovich_Aivazovsky_-_Constantinople_(detail).JPG"),
    ];
}
