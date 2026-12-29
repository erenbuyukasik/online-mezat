CREATE EXTENSION IF NOT EXISTS pgcrypto;

CREATE TABLE roller (
    rol_id    smallint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    rol_adi   varchar(20) NOT NULL CONSTRAINT uq_roller_adi UNIQUE
);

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

CREATE UNIQUE INDEX uq_kullanici_adi    ON kullanicilar (lower(kullanici_adi COLLATE "C"));
CREATE UNIQUE INDEX uq_kullanici_eposta ON kullanicilar (lower(eposta COLLATE "C"));
CREATE INDEX ix_kullanici_rol ON kullanicilar (rol_id);

CREATE TABLE kategoriler (
    kategori_id      integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    ust_kategori_id  integer CONSTRAINT fk_kategori_ust REFERENCES kategoriler,
    kategori_adi     varchar(60) NOT NULL,
    aciklama         varchar(250),
    aktif            boolean NOT NULL DEFAULT true,
    CONSTRAINT uq_kategori_adi UNIQUE NULLS NOT DISTINCT (ust_kategori_id, kategori_adi),
    CONSTRAINT ck_kategori_ust CHECK (ust_kategori_id <> kategori_id)
);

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
    CONSTRAINT ck_ilan_karar        CHECK ((moderator_id IS NULL) = (karar_tarihi IS NULL)),
    CONSTRAINT ck_ilan_moderator    CHECK (durum IN ('beklemede', 'iptal') OR moderator_id IS NOT NULL)
);

CREATE INDEX ix_ilan_durum_bitis ON ilanlar (durum, bitis_tarihi);
CREATE INDEX ix_ilan_kategori    ON ilanlar (kategori_id);
CREATE INDEX ix_ilan_satici      ON ilanlar (satici_id);
CREATE INDEX ix_ilan_moderator   ON ilanlar (moderator_id);

CREATE TABLE ilan_gorselleri (
    ilan_id     integer      NOT NULL CONSTRAINT fk_gorsel_ilan REFERENCES ilanlar ON DELETE CASCADE,
    sira_no     smallint     NOT NULL,
    dosya_yolu  varchar(250) NOT NULL,
    CONSTRAINT pk_ilan_gorselleri PRIMARY KEY (ilan_id, sira_no),
    CONSTRAINT ck_gorsel_sira CHECK (sira_no BETWEEN 1 AND 5)
);

CREATE TABLE teklifler (
    teklif_id      integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    ilan_id        integer       NOT NULL CONSTRAINT fk_teklif_ilan REFERENCES ilanlar,
    kullanici_id   integer       NOT NULL CONSTRAINT fk_teklif_kullanici REFERENCES kullanicilar,
    tutar          numeric(12,2) NOT NULL,
    teklif_tarihi  timestamptz   NOT NULL DEFAULT now(),
    CONSTRAINT ck_teklif_tutar CHECK (tutar > 0),
    CONSTRAINT uq_teklif_ilan_tutar UNIQUE (ilan_id, tutar),
    CONSTRAINT uq_teklif_ilan_teklif UNIQUE (ilan_id, teklif_id)
);

CREATE INDEX ix_teklif_kullanici ON teklifler (kullanici_id);

CREATE TABLE favoriler (
    kullanici_id    integer     NOT NULL CONSTRAINT fk_favori_kullanici REFERENCES kullanicilar ON DELETE CASCADE,
    ilan_id         integer     NOT NULL CONSTRAINT fk_favori_ilan REFERENCES ilanlar ON DELETE CASCADE,
    eklenme_tarihi  timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_favoriler PRIMARY KEY (kullanici_id, ilan_id)
);

CREATE INDEX ix_favori_ilan ON favoriler (ilan_id);

CREATE TABLE satislar (
    ilan_id       integer     PRIMARY KEY CONSTRAINT fk_satis_ilan REFERENCES ilanlar,
    teklif_id     integer     NOT NULL CONSTRAINT uq_satis_teklif UNIQUE,
    satis_tarihi  timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT fk_satis_teklif FOREIGN KEY (ilan_id, teklif_id) REFERENCES teklifler (ilan_id, teklif_id)
);

CREATE INDEX ix_satis_tarih ON satislar (satis_tarihi);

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
