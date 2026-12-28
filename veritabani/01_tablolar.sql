-- Online Mezat Yönetim Sistemi: tablolar, kısıtlar ve index'ler

CREATE EXTENSION IF NOT EXISTS pgcrypto;  -- örnek kullanıcıların şifre hash'leri için

-- ---------------------------------------------------------------- roller
CREATE TABLE roller (
    rol_id    smallint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    rol_adi   varchar(20) NOT NULL CONSTRAINT uq_roller_adi UNIQUE
);

-- ---------------------------------------------------------- kullanicilar
CREATE TABLE kullanicilar (
    kullanici_id   integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    rol_id         smallint     NOT NULL CONSTRAINT fk_kullanici_rol REFERENCES roller,
    ad             varchar(50)  NOT NULL,
    soyad          varchar(50)  NOT NULL,
    kullanici_adi  varchar(30)  NOT NULL,
    eposta         varchar(120) NOT NULL,
    sifre_hash     varchar(100) NOT NULL,
    telefon        varchar(15),
    aktif          boolean      NOT NULL DEFAULT true,
    kayit_tarihi   timestamptz  NOT NULL DEFAULT now(),
    CONSTRAINT ck_kullanici_adi CHECK (kullanici_adi ~ '^[A-Za-z0-9_.]{3,30}$'),
    CONSTRAINT ck_kullanici_eposta CHECK (eposta ~ '^[^@[:space:]]+@[^@[:space:]]+\.[^@[:space:]]+$'),
    CONSTRAINT ck_kullanici_telefon CHECK (telefon ~ '^\+?[0-9]{10,14}$')
);

-- Büyük/küçük harf farkıyla ikinci hesap açılamasın.
-- COLLATE "C": Türkçe sıralamada lower('I') = 'ı' olur, e-postada bunu istemiyoruz.
CREATE UNIQUE INDEX uq_kullanici_adi    ON kullanicilar (lower(kullanici_adi COLLATE "C"));
CREATE UNIQUE INDEX uq_kullanici_eposta ON kullanicilar (lower(eposta COLLATE "C"));
CREATE INDEX ix_kullanici_rol ON kullanicilar (rol_id);

-- ----------------------------------------------------------- kategoriler
CREATE TABLE kategoriler (
    kategori_id      integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    ust_kategori_id  integer CONSTRAINT fk_kategori_ust REFERENCES kategoriler,
    kategori_adi     varchar(60) NOT NULL,
    aciklama         varchar(250),
    aktif            boolean NOT NULL DEFAULT true,
    CONSTRAINT uq_kategori_adi UNIQUE NULLS NOT DISTINCT (ust_kategori_id, kategori_adi),
    CONSTRAINT ck_kategori_ust CHECK (ust_kategori_id <> kategori_id)
);

-- --------------------------------------------------------------- ilanlar
CREATE TABLE ilanlar (
    ilan_id           integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    satici_id         integer       NOT NULL CONSTRAINT fk_ilan_satici REFERENCES kullanicilar,
    kategori_id       integer       NOT NULL CONSTRAINT fk_ilan_kategori REFERENCES kategoriler,
    moderator_id      integer       CONSTRAINT fk_ilan_moderator REFERENCES kullanicilar,
    baslik            varchar(120)  NOT NULL,
    aciklama          text          NOT NULL,
    baslangic_fiyati  numeric(12,2) NOT NULL,
    min_artis         numeric(12,2) NOT NULL DEFAULT 10,
    guncel_fiyat      numeric(12,2) NOT NULL,
    durum             varchar(12)   NOT NULL DEFAULT 'beklemede',
    red_nedeni        varchar(250),
    olusturma_tarihi  timestamptz   NOT NULL DEFAULT now(),
    karar_tarihi      timestamptz,
    bitis_tarihi      timestamptz   NOT NULL,
    CONSTRAINT ck_ilan_baslik       CHECK (length(trim(baslik)) >= 5),
    CONSTRAINT ck_ilan_baslangic    CHECK (baslangic_fiyati > 0),
    CONSTRAINT ck_ilan_min_artis    CHECK (min_artis > 0),
    CONSTRAINT ck_ilan_guncel_fiyat CHECK (guncel_fiyat >= baslangic_fiyati),
    CONSTRAINT ck_ilan_bitis        CHECK (bitis_tarihi > olusturma_tarihi),
    CONSTRAINT ck_ilan_durum        CHECK (durum IN
        ('beklemede', 'aktif', 'reddedildi', 'satildi', 'satilmadi', 'iptal')),
    CONSTRAINT ck_ilan_red_nedeni   CHECK ((durum = 'reddedildi') = (red_nedeni IS NOT NULL)),
    -- Karar verilmişse kimin, ne zaman verdiği bellidir.
    CONSTRAINT ck_ilan_karar        CHECK ((moderator_id IS NULL) = (karar_tarihi IS NULL)),
    CONSTRAINT ck_ilan_moderator    CHECK (durum IN ('beklemede', 'iptal') OR moderator_id IS NOT NULL)
);

CREATE INDEX ix_ilan_durum_bitis ON ilanlar (durum, bitis_tarihi);
CREATE INDEX ix_ilan_kategori    ON ilanlar (kategori_id);
CREATE INDEX ix_ilan_satici      ON ilanlar (satici_id);
CREATE INDEX ix_ilan_moderator   ON ilanlar (moderator_id);

-- ------------------------------------------- ilan_gorselleri (zayıf varlık)
CREATE TABLE ilan_gorselleri (
    ilan_id     integer      NOT NULL CONSTRAINT fk_gorsel_ilan REFERENCES ilanlar ON DELETE CASCADE,
    sira_no     smallint     NOT NULL,
    dosya_yolu  varchar(250) NOT NULL,
    CONSTRAINT pk_ilan_gorselleri PRIMARY KEY (ilan_id, sira_no),
    CONSTRAINT ck_gorsel_sira CHECK (sira_no BETWEEN 1 AND 5)
);

-- ------------------------------------------------------------- teklifler
CREATE TABLE teklifler (
    teklif_id      integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    ilan_id        integer       NOT NULL CONSTRAINT fk_teklif_ilan REFERENCES ilanlar,
    kullanici_id   integer       NOT NULL CONSTRAINT fk_teklif_kullanici REFERENCES kullanicilar,
    tutar          numeric(12,2) NOT NULL,
    teklif_tarihi  timestamptz   NOT NULL DEFAULT now(),
    CONSTRAINT ck_teklif_tutar CHECK (tutar > 0),
    -- Aynı ilana aynı tutarda iki teklif olamaz; en yüksek teklif hep tektir.
    CONSTRAINT uq_teklif_ilan_tutar UNIQUE (ilan_id, tutar),
    -- satislar tablosundaki bileşik yabancı anahtarın hedefi.
    CONSTRAINT uq_teklif_ilan_teklif UNIQUE (ilan_id, teklif_id)
);

CREATE INDEX ix_teklif_kullanici ON teklifler (kullanici_id);

-- ------------------------------------------------------------- favoriler
CREATE TABLE favoriler (
    kullanici_id    integer     NOT NULL CONSTRAINT fk_favori_kullanici REFERENCES kullanicilar ON DELETE CASCADE,
    ilan_id         integer     NOT NULL CONSTRAINT fk_favori_ilan REFERENCES ilanlar ON DELETE CASCADE,
    eklenme_tarihi  timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_favoriler PRIMARY KEY (kullanici_id, ilan_id)
);

CREATE INDEX ix_favori_ilan ON favoriler (ilan_id);

-- -------------------------------------------------------------- satislar
-- Alıcı ve satış tutarı burada tekrarlanmaz (3NF): kazanan tekliften okunur.
CREATE TABLE satislar (
    ilan_id       integer     PRIMARY KEY CONSTRAINT fk_satis_ilan REFERENCES ilanlar,
    teklif_id     integer     NOT NULL CONSTRAINT uq_satis_teklif UNIQUE,
    satis_tarihi  timestamptz NOT NULL DEFAULT now(),
    -- Kazanan teklif, satılan ilana ait olmak zorundadır.
    CONSTRAINT fk_satis_teklif FOREIGN KEY (ilan_id, teklif_id) REFERENCES teklifler (ilan_id, teklif_id)
);

CREATE INDEX ix_satis_tarih ON satislar (satis_tarihi);

-- --------------------------------------------------------- islem_loglari
CREATE TABLE islem_loglari (
    log_id        bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    kullanici_id  integer     CONSTRAINT fk_log_kullanici REFERENCES kullanicilar ON DELETE SET NULL,
    tablo_adi     varchar(30) NOT NULL,
    kayit_id      integer     NOT NULL,
    islem         varchar(10) NOT NULL,
    eski_veri     jsonb,
    yeni_veri     jsonb,
    islem_tarihi  timestamptz NOT NULL DEFAULT clock_timestamp(),
    CONSTRAINT ck_log_islem CHECK (islem IN ('INSERT', 'UPDATE', 'DELETE'))
);

CREATE INDEX ix_log_tarih     ON islem_loglari (islem_tarihi DESC);
CREATE INDEX ix_log_kullanici ON islem_loglari (kullanici_id);

-- --------------------------------------------------------- açıklamalar
COMMENT ON TABLE roller          IS 'Kullanıcı tipleri: Admin, Moderatör, Üye';
COMMENT ON TABLE kullanicilar    IS 'Sisteme giriş yapan herkes';
COMMENT ON TABLE kategoriler     IS 'İlan kategorileri; üst kategori için kendine referans verir';
COMMENT ON TABLE ilanlar         IS 'Açık artırmaya çıkarılan ürünler';
COMMENT ON TABLE ilan_gorselleri IS 'İlan fotoğrafları; ilan olmadan var olamaz (zayıf varlık)';
COMMENT ON TABLE teklifler       IS 'Üyelerin ilanlara verdiği teklifler';
COMMENT ON TABLE favoriler       IS 'Üyelerin takip ettiği ilanlar (çoka çok ilişki)';
COMMENT ON TABLE satislar        IS 'Satışla kapanan mezatlar ve kazanan teklifler';
COMMENT ON TABLE islem_loglari   IS 'Trigger ile doldurulan değişiklik kayıtları';

COMMENT ON COLUMN kullanicilar.sifre_hash   IS 'BCrypt hash; şifrenin kendisi saklanmaz';
COMMENT ON COLUMN ilanlar.guncel_fiyat      IS 'En yüksek teklif; performans için tutulan türetilmiş değer, trigger günceller';
COMMENT ON COLUMN ilanlar.min_artis         IS 'Yeni teklifin güncel fiyatı en az ne kadar geçeceği';
COMMENT ON COLUMN ilanlar.moderator_id      IS 'İlanı onaylayan, reddeden ya da iptal eden kullanıcı';
COMMENT ON COLUMN ilanlar.karar_tarihi      IS 'Kararın zamanı; onaylanan ilanda mezatın başlangıcıdır';
COMMENT ON COLUMN ilan_gorselleri.sira_no   IS 'İlan içindeki sıra; 1 numara kapak görselidir';
COMMENT ON COLUMN islem_loglari.kullanici_id IS 'İşlemi yapan; sistem işlemlerinde boştur';
