# Veritabanı Tasarımı

Online Mezat Yönetim Sistemi'nin tasarım notları. Rapordaki "Veri Tabanı Tasarım Aşamaları" bölümü bu belgeden yazılacak. Kesin tanımlar [veritabani](../veritabani/) klasöründeki SQL dosyalarındadır.

## 1. Kavramsal tasarım

### Varlıklar

| Varlık | Tip | Açıklama |
|---|---|---|
| Rol | Güçlü | Admin, Moderatör, Üye |
| Kullanıcı | Güçlü | Sisteme giriş yapan herkes |
| Kategori | Güçlü | Üst kategoriye bağlanabilen ürün grubu |
| İlan | Güçlü | Açık artırmaya çıkarılan ürün |
| Teklif | Güçlü | Kendi kimliği olan teklif kaydı |
| İlan görseli | **Zayıf** | Yalnızca ait olduğu ilanla tanımlanır; kısmi anahtarı `sira_no` |
| Satış | **Zayıf** | Kimliğini satılan ilandan alır |
| İşlem logu | Güçlü | Trigger'ın yazdığı değişiklik kaydı |

`favoriler` bir varlık değil, Kullanıcı ile İlan arasındaki çoka çok ilişkinin tablosudur.

### İlişkiler

| İlişki | Tip | Katılım |
|---|---|---|
| Rol – Kullanıcı | 1:N | Her kullanıcının bir rolü vardır |
| Kategori – Kategori (üst) | 1:N | Ana kategorinin üstü yoktur |
| Kategori – İlan | 1:N | Her ilanın bir kategorisi vardır |
| Kullanıcı – İlan (satar) | 1:N | Her ilanın bir satıcısı vardır |
| Kullanıcı – İlan (karar verir) | 1:N | Bekleyen ilanda moderatör boştur |
| İlan – İlan görseli | 1:N | Görsel ilansız olamaz |
| Kullanıcı – Teklif | 1:N | Her teklifin bir sahibi vardır |
| İlan – Teklif | 1:N | Her teklif bir ilana aittir |
| Kullanıcı – İlan (favori) | **M:N** | İki taraf da isteğe bağlı |
| İlan – Satış | **1:1** | Satılmayan ilanın satış kaydı olmaz |
| Teklif – Satış | **1:1** | Satışı tek bir teklif kazanır |
| Kullanıcı – İşlem logu | 1:N | Sistem işlemlerinde kullanıcı boştur |

### ER diyagramı

```mermaid
erDiagram
    roller ||--o{ kullanicilar : "sahiptir"
    kategoriler |o--o{ kategoriler : "üst kategori"
    kategoriler ||--o{ ilanlar : "içerir"
    kullanicilar ||--o{ ilanlar : "satar"
    kullanicilar |o--o{ ilanlar : "karar verir"
    ilanlar ||--o{ ilan_gorselleri : "gösterilir"
    kullanicilar ||--o{ teklifler : "verir"
    ilanlar ||--o{ teklifler : "alır"
    kullanicilar ||--o{ favoriler : "ekler"
    ilanlar ||--o{ favoriler : "eklenir"
    ilanlar ||--o| satislar : "satılır"
    teklifler ||--o| satislar : "kazanır"
    kullanicilar |o--o{ islem_loglari : "yapar"

    roller {
        smallint rol_id PK
        varchar rol_adi UK
    }
    kullanicilar {
        integer kullanici_id PK
        smallint rol_id FK
        varchar ad
        varchar soyad
        varchar kullanici_adi UK
        varchar eposta UK
        varchar sifre_hash
        varchar telefon
        boolean aktif
        timestamptz kayit_tarihi
    }
    kategoriler {
        integer kategori_id PK
        integer ust_kategori_id FK
        varchar kategori_adi
        varchar aciklama
        boolean aktif
    }
    ilanlar {
        integer ilan_id PK
        integer satici_id FK
        integer kategori_id FK
        integer moderator_id FK
        varchar baslik
        text aciklama
        numeric baslangic_fiyati
        numeric min_artis
        numeric guncel_fiyat
        varchar durum
        varchar red_nedeni
        timestamptz olusturma_tarihi
        timestamptz karar_tarihi
        timestamptz bitis_tarihi
    }
    ilan_gorselleri {
        integer ilan_id PK, FK
        smallint sira_no PK
        varchar dosya_yolu
    }
    teklifler {
        integer teklif_id PK
        integer ilan_id FK
        integer kullanici_id FK
        numeric tutar
        timestamptz teklif_tarihi
    }
    favoriler {
        integer kullanici_id PK, FK
        integer ilan_id PK, FK
        timestamptz eklenme_tarihi
    }
    satislar {
        integer ilan_id PK, FK
        integer teklif_id FK, UK
        timestamptz satis_tarihi
    }
    islem_loglari {
        bigint log_id PK
        integer kullanici_id FK
        varchar tablo_adi
        integer kayit_id
        varchar islem
        jsonb eski_veri
        jsonb yeni_veri
        timestamptz islem_tarihi
    }
```

## 2. Mantıksal tasarım: normalleştirme

Örnek, bir ilanın sayfasında görünen bütün bilgileri tek kayıtta tutan formdan başlar.

**UNF.** Parantez içindekiler tekrar eden gruplardır.

> İLAN(ilan_id, baslik, baslangic_fiyati, durum, bitis_tarihi, kategori_id, kategori_adi, satici_id, satici_adi, satici_eposta, satici_rol_id, satici_rol_adi, satis_tarihi, {sira_no, dosya_yolu}, {teklif_id, tutar, teklif_tarihi, teklif_veren_id, teklif_veren_adi, teklif_veren_eposta})

**1NF.** Tekrar eden gruplar ayrı tablolara çıkar, her hücrede tek değer kalır.

> İLAN(**ilan_id**, baslik, ..., kategori_id, kategori_adi, satici_id, satici_adi, satici_eposta, satici_rol_id, satici_rol_adi, satis_tarihi)
> GÖRSEL(**ilan_id, sira_no**, dosya_yolu)
> TEKLİF(**ilan_id, teklif_id**, tutar, teklif_tarihi, teklif_veren_id, teklif_veren_adi, teklif_veren_eposta)

**2NF.** Anahtarın yalnızca bir parçasına bağlı sütun kalmaz. TEKLİF'te `teklif_id` tek başına her şeyi belirler (`teklif_id → ilan_id, tutar, ...`), bu yüzden anahtar `teklif_id` olur ve `ilan_id` yabancı anahtara dönüşür. GÖRSEL'de `dosya_yolu` anahtarın tamamına bağlıdır, değişmez.

> TEKLİF(**teklif_id**, ilan_id, tutar, teklif_tarihi, teklif_veren_id, teklif_veren_adi, teklif_veren_eposta)

**3NF.** Anahtar olmayan bir sütuna bağlı sütun kalmaz. Kaldırılan geçişli bağımlılıklar:

- `kategori_id → kategori_adi`: `kategoriler`
- `satici_id → satici_adi, satici_eposta, satici_rol_id` ve `teklif_veren_id → ...`: ikisi de `kullanicilar`
- `satici_rol_id → satici_rol_adi`: `roller`

Satış bilgisi yalnızca satılan ilanlarda bulunduğu için `satislar` tablosuna ayrılır. Alıcı ve satış tutarı burada tekrarlanmaz; `teklif_id` üzerinden okunur.

### Bilinçli istisnalar

- **`ilanlar.guncel_fiyat` türetilmiş bir değerdir** (en yüksek teklif). İlan listesi ve fiyat sıralaması her seferinde teklifleri taramasın diye saklanır. Tutarlılığını trigger sağlar; uygulamanın bu sütunu değiştirme yetkisi yoktur.
- **`islem_loglari` JSONB kullanır.** Farklı tabloların satırları tek yapıda saklanır. Kayıtlar yalnızca denetim içindir, iş kuralları bunlara dayanmaz.

## 3. Fiziksel tasarım

| Konu | Dosya |
|---|---|
| Tablolar, kısıtlar, index'ler | `01_tablolar.sql` |
| Trigger'lar | `02_triggerlar.sql` |
| Prosedürler | `03_prosedurler.sql` |
| Liste ve rapor view'ları | `04_viewlar.sql` |
| İlk veriler | `05_ilk_veriler.sql` |
| Uygulama kullanıcısının yetkileri | `06_yetkiler.sql` |

### İlan durumları

| Durum | Nasıl geçilir |
|---|---|
| `beklemede` | Üye ilan açar |
| `aktif` | `ilan_karar_ver` ile onay |
| `reddedildi` | `ilan_karar_ver` ile ret; neden zorunlu |
| `satildi`, `satilmadi` | `suresi_dolan_mezatlari_kapat` |
| `iptal` | Moderatör ya da admin, `ilan_iptal_et` |

### Teklif kuralları

- Yalnızca aktif üyeler teklif verir; satıcı kendi ilanına veremez.
- İlk teklif en az başlangıç fiyatı, sonrakiler en az güncel fiyat + en az artış kadar olur.
- En yüksek teklifin sahibi yeni teklif veremez, teklifini yükseltir.
- Teklif mezat bitene kadar yükseltilebilir ya da geri çekilebilir.
- Aynı anda gelen teklifler ilan satırı kilitlenerek sıraya alınır.
