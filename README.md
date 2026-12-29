# Online Mezat (Açık Artırma) Yönetim Sistemi

Gazi Üniversitesi BMT-311 Veri Tabanı Yönetim Sistemleri dersi projesi. ASP.NET Core MVC ve PostgreSQL ile yazılmış açık artırma uygulaması.

## Özellikler

- Üç rol: Admin, Moderatör, Üye
- İlan ekleme, güncelleme, silme, listeleme ve arama; fotoğraf yükleme
- Moderatör onayı ya da nedeniyle ret
- Teklif verme, yükseltme, geri çekme; süresi dolan mezatın kendiliğinden kapanması
- Kategori, aylık satış ve en çok teklif raporları (Excel ve PDF)
- Trigger ile tutulan güncel fiyat ve işlem logu, prosedürle denetlenen teklif kuralları

## Gerekenler

- .NET 9 SDK
- PostgreSQL 18

## Kurulum

Komutlar PowerShell'de, projenin ana klasöründe çalıştırılır. İlk iki komut `postgres` kullanıcısının şifresini sorar.

1. Veritabanını oluşturun:

   ```powershell
   & "C:\Program Files\PostgreSQL\18\bin\psql.exe" -U postgres -f veritabani\kur.sql
   ```

2. Uygulamanın veritabanı şifresini oluşturun (şifre proje klasörüne yazılmaz):

   ```powershell
   powershell -ExecutionPolicy Bypass -File veritabani\sifre-ayarla.ps1
   ```

3. Uygulamayı başlatın ve <http://localhost:5080> adresini açın:

   ```powershell
   dotnet run --project MezatWeb
   ```

Örnek hesaplar `admin`, `moderator1` ve `ayse` gibi kullanıcı adlarıyla açılır. Ortak deneme şifresi `veritabani/05_ilk_veriler.sql` dosyasındaki `crypt(...)` satırındadır; yalnızca yerel deneme içindir.

## Testler

Testler sonunda yaptığı değişiklikleri geri alır.

```powershell
& "C:\Program Files\PostgreSQL\18\bin\psql.exe" -U postgres -d mezat_db -f veritabani\testler.sql
```

## Klasörler

| Klasör | İçerik |
|---|---|
| `MezatWeb` | Web uygulaması |
| `veritabani` | Tablolar, trigger'lar, prosedürler, view'lar, ilk veriler, yetkiler, testler |
| `dokumanlar` | Tasarım notları ve fotoğraf kaynakları |

Fotoğrafların sahipleri ve lisansları [dokumanlar/fotograf-kaynaklari.md](dokumanlar/fotograf-kaynaklari.md) dosyasındadır.
