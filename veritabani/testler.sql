-- Veritabanı testleri. Sonunda ROLLBACK yapar, örnek veriler değişmez.
-- Çalıştırma: psql -U postgres -d mezat_db -f testler.sql
\set ON_ERROR_STOP on
\encoding UTF8
\set QUIET on
BEGIN;

-- Verilen SQL beklenen hatayı veriyor mu?
CREATE FUNCTION pg_temp.hata_bekle(p_ad text, p_sql text, p_beklenen text) RETURNS void
LANGUAGE plpgsql AS $$
DECLARE
    v_hata text;
BEGIN
    BEGIN
        EXECUTE p_sql;
    EXCEPTION WHEN OTHERS THEN
        v_hata := SQLERRM;
    END;
    IF v_hata IS NULL THEN
        RAISE EXCEPTION 'KALDI: % (hata vermedi)', p_ad;
    ELSIF position(p_beklenen IN v_hata) = 0 THEN
        RAISE EXCEPTION 'KALDI: % (farklı hata: %)', p_ad, v_hata;
    END IF;
    RAISE NOTICE 'GEÇTİ: %', p_ad;
END;
$$;

CREATE FUNCTION pg_temp.dogrula(p_ad text, p_kosul boolean) RETURNS void
LANGUAGE plpgsql AS $$
BEGIN
    IF p_kosul IS NOT TRUE THEN
        RAISE EXCEPTION 'KALDI: %', p_ad;
    END IF;
    RAISE NOTICE 'GEÇTİ: %', p_ad;
END;
$$;

DO $$
DECLARE
    v_ilan    integer;  -- süren mezat
    v_eski    integer;  -- süresi dolmuş, teklifli
    v_bos     integer;  -- süresi dolmuş, teklifsiz
    v_bekle   integer;  -- onay bekleyen
    v_t1      integer;
    v_t2      integer;
    v_sayi    integer;
BEGIN
    -- Kullanıcılar: 1 admin, 2 moderatör, 4-10 üye. Satıcı 4.
    INSERT INTO ilanlar (satici_id, kategori_id, baslik, aciklama, baslangic_fiyati, min_artis, bitis_tarihi)
    VALUES (4, 5, 'Test ilanı', 'Açıklama', 100, 10, now() + interval '1 day') RETURNING ilan_id INTO v_ilan;

    PERFORM pg_temp.dogrula('Yeni ilan beklemede açılır, güncel fiyat başlangıca eşitlenir',
        (SELECT durum = 'beklemede' AND guncel_fiyat = 100 FROM ilanlar WHERE ilan_id = v_ilan));

    -- Onay akışı
    PERFORM pg_temp.hata_bekle('Onaysız ilana teklif verilemez',
        format('CALL teklif_ver(%s, 5, 100)', v_ilan), 'teklife açık değil');
    PERFORM pg_temp.hata_bekle('Üye ilan onaylayamaz',
        format('CALL ilan_karar_ver(%s, 5, true)', v_ilan), 'yetkiniz yok');
    PERFORM pg_temp.hata_bekle('Nedensiz ret olmaz',
        format('CALL ilan_karar_ver(%s, 2, false, '' '')', v_ilan), 'Ret nedeni');
    CALL ilan_karar_ver(v_ilan, 2, true);
    PERFORM pg_temp.dogrula('Moderatör onayı ilanı aktif yapar',
        (SELECT durum = 'aktif' AND moderator_id = 2 FROM ilanlar WHERE ilan_id = v_ilan));
    PERFORM pg_temp.hata_bekle('Aynı ilana ikinci karar verilemez',
        format('CALL ilan_karar_ver(%s, 2, true)', v_ilan), 'zaten karar');
    PERFORM pg_temp.hata_bekle('Aktif ilanın içeriği değiştirilemez',
        format('UPDATE ilanlar SET baslangic_fiyati = 50 WHERE ilan_id = %s', v_ilan), 'onay bekleyen');

    -- Teklif verme
    PERFORM pg_temp.hata_bekle('Satıcı kendi ilanına teklif veremez',
        format('CALL teklif_ver(%s, 4, 100)', v_ilan), 'Kendi ilanınıza');
    PERFORM pg_temp.hata_bekle('Moderatör teklif veremez',
        format('CALL teklif_ver(%s, 2, 100)', v_ilan), 'yetkiniz yok');
    PERFORM pg_temp.hata_bekle('Başlangıç fiyatının altında teklif olmaz',
        format('CALL teklif_ver(%s, 5, 99)', v_ilan), 'en az 100');
    PERFORM pg_temp.hata_bekle('Tutarsız teklif olmaz',
        format('CALL teklif_ver(%s, 5, NULL)', v_ilan), 'en az 100');
    CALL teklif_ver(v_ilan, 5, 100, v_t1);
    PERFORM pg_temp.hata_bekle('Lider kendini geçemez',
        format('CALL teklif_ver(%s, 5, 200)', v_ilan), 'zaten sizin');
    PERFORM pg_temp.hata_bekle('En az artış kuralı',
        format('CALL teklif_ver(%s, 6, 109)', v_ilan), 'en az 110');
    CALL teklif_ver(v_ilan, 6, 110, v_t2);
    PERFORM pg_temp.dogrula('Trigger: yeni teklif güncel fiyatı artırır',
        (SELECT guncel_fiyat = 110 FROM ilanlar WHERE ilan_id = v_ilan));

    -- Güncelleme ve geri çekme
    PERFORM pg_temp.hata_bekle('Başkasının teklifi güncellenemez',
        format('CALL teklif_guncelle(%s, 5, 500)', v_t2), 'Teklif bulunamadı');
    PERFORM pg_temp.hata_bekle('Güncellemede de en az artış aranır',
        format('CALL teklif_guncelle(%s, 5, 115)', v_t1), 'en az 120');
    CALL teklif_guncelle(v_t1, 5, 150);
    PERFORM pg_temp.dogrula('Trigger: yükseltilen teklif güncel fiyatı artırır',
        (SELECT guncel_fiyat = 150 FROM ilanlar WHERE ilan_id = v_ilan));
    PERFORM pg_temp.hata_bekle('Başkasının teklifi geri çekilemez',
        format('CALL teklif_geri_cek(%s, 5)', v_t2), 'Teklif bulunamadı');
    CALL teklif_geri_cek(v_t1, 5);
    PERFORM pg_temp.dogrula('Trigger: geri çekilen teklif güncel fiyatı düşürür',
        (SELECT guncel_fiyat = 110 FROM ilanlar WHERE ilan_id = v_ilan));
    CALL teklif_geri_cek(v_t2, 6);
    PERFORM pg_temp.dogrula('Trigger: teklif kalmayınca başlangıç fiyatına döner',
        (SELECT guncel_fiyat = 100 FROM ilanlar WHERE ilan_id = v_ilan));

    -- Kapatma (önce örnek verilerden bu arada süresi dolanlar kapatılır)
    CALL suresi_dolan_mezatlari_kapat(v_sayi);
    INSERT INTO ilanlar (satici_id, kategori_id, baslik, aciklama, baslangic_fiyati, min_artis,
                         durum, moderator_id, olusturma_tarihi, karar_tarihi, bitis_tarihi)
    VALUES (4, 5, 'Teklifli eski', 'x', 100, 10, 'aktif', 2, now() - interval '3 days', now() - interval '3 days', now() - interval '1 minute')
    RETURNING ilan_id INTO v_eski;
    INSERT INTO ilanlar (satici_id, kategori_id, baslik, aciklama, baslangic_fiyati, min_artis,
                         durum, moderator_id, olusturma_tarihi, karar_tarihi, bitis_tarihi)
    VALUES (4, 5, 'Teklifsiz eski', 'x', 100, 10, 'aktif', 2, now() - interval '3 days', now() - interval '3 days', now() - interval '1 minute')
    RETURNING ilan_id INTO v_bos;
    INSERT INTO teklifler (ilan_id, kullanici_id, tutar) VALUES (v_eski, 5, 100), (v_eski, 6, 130);

    PERFORM pg_temp.hata_bekle('Süresi dolan mezata teklif verilemez',
        format('CALL teklif_ver(%s, 7, 500)', v_eski), 'süresi doldu');
    CALL suresi_dolan_mezatlari_kapat(v_sayi);
    PERFORM pg_temp.dogrula('Süresi dolan iki mezat kapanır', v_sayi = 2);
    PERFORM pg_temp.dogrula('Satışı en yüksek teklif kazanır',
        (SELECT alici_id = 6 AND satis_tutari = 130 FROM v_satis_detay WHERE ilan_id = v_eski)
        AND (SELECT durum = 'satildi' FROM ilanlar WHERE ilan_id = v_eski));
    PERFORM pg_temp.dogrula('Teklifsiz mezat satılmadı olur',
        (SELECT durum = 'satilmadi' FROM ilanlar WHERE ilan_id = v_bos)
        AND NOT EXISTS (SELECT 1 FROM satislar WHERE ilan_id = v_bos));
    CALL suresi_dolan_mezatlari_kapat(v_sayi);
    PERFORM pg_temp.dogrula('İkinci çağrı bir şey kapatmaz', v_sayi = 0);

    -- Bütünlük kısıtları
    PERFORM pg_temp.hata_bekle('Teklifi olan ilan silinemez',
        format('DELETE FROM ilanlar WHERE ilan_id = %s', v_eski), 'fk_teklif_ilan');
    PERFORM pg_temp.hata_bekle('Satışa başka ilanın teklifi bağlanamaz',
        format('UPDATE satislar SET teklif_id = (SELECT min(teklif_id) FROM teklifler WHERE ilan_id = 9) WHERE ilan_id = %s', v_eski),
        'fk_satis_teklif');
    PERFORM pg_temp.hata_bekle('E-posta büyük harfle ikinci kez alınamaz',
        $q$INSERT INTO kullanicilar (rol_id, ad, soyad, kullanici_adi, eposta, sifre_hash)
           VALUES (3, 'A', 'B', 'yeni_uye', 'ELIF@EXAMPLE.COM', 'x')$q$, 'uq_kullanici_eposta');
    PERFORM pg_temp.hata_bekle('Aynı ana kategori iki kez açılamaz',
        $q$INSERT INTO kategoriler (kategori_adi) VALUES ('Elektronik')$q$, 'uq_kategori_adi');

    INSERT INTO ilan_gorselleri VALUES (v_ilan, 1, '/x.jpg');
    DELETE FROM ilanlar WHERE ilan_id = v_ilan;
    PERFORM pg_temp.dogrula('Zayıf varlık: ilan silinince görselleri de silinir',
        NOT EXISTS (SELECT 1 FROM ilan_gorselleri WHERE ilan_id = v_ilan));

    -- İptal
    INSERT INTO ilanlar (satici_id, kategori_id, baslik, aciklama, baslangic_fiyati, min_artis, bitis_tarihi)
    VALUES (4, 5, 'İptal edilecek', 'x', 100, 10, now() + interval '1 day') RETURNING ilan_id INTO v_bekle;
    CALL ilan_iptal_et(v_bekle, 1);
    PERFORM pg_temp.dogrula('Admin ilanı iptal edebilir',
        (SELECT durum = 'iptal' FROM ilanlar WHERE ilan_id = v_bekle));
    PERFORM pg_temp.hata_bekle('Satılmış ilan iptal edilemez',
        format('CALL ilan_iptal_et(%s, 1)', v_eski), 'iptal edilebilir durumda değil');

    -- Log
    PERFORM set_config('app.kullanici_id', '1', true);
    UPDATE kullanicilar SET sifre_hash = 'yeni', telefon = '05551112233' WHERE kullanici_id = 10;
    PERFORM pg_temp.dogrula('Log: kim, ne, eski ve yeni değer yazılır; şifre yazılmaz',
        (SELECT kullanici_id = 1 AND islem = 'UPDATE' AND tablo_adi = 'kullanicilar' AND kayit_id = 10
                AND eski_veri ->> 'telefon' IS NULL AND yeni_veri ->> 'telefon' = '05551112233'
                AND NOT yeni_veri ? 'sifre_hash' AND NOT eski_veri ? 'sifre_hash'
           FROM islem_loglari ORDER BY log_id DESC LIMIT 1));
    PERFORM set_config('app.kullanici_id', '', true);
END;
$$;

-- Uygulama kullanıcısının yetkileri
DO $$ BEGIN
    EXECUTE format('GRANT USAGE ON SCHEMA %s TO mezat_app', pg_my_temp_schema()::regnamespace);
END; $$;
SET LOCAL ROLE mezat_app;
DO $$
DECLARE
    v_ilan    integer;
    v_teklif  integer;
BEGIN
    INSERT INTO ilanlar (satici_id, kategori_id, baslik, aciklama, baslangic_fiyati, bitis_tarihi)
    VALUES (10, 14, 'Uygulamadan ilan', 'x', 50, now() + interval '2 days') RETURNING ilan_id INTO v_ilan;
    INSERT INTO favoriler (kullanici_id, ilan_id) VALUES (6, v_ilan);
    CALL ilan_karar_ver(v_ilan, 2, true);
    CALL teklif_ver(v_ilan, 6, 75, v_teklif);
    PERFORM pg_temp.dogrula('mezat_app ilan ve favori ekler, prosedürle teklif verir',
        (SELECT guncel_fiyat = 75 AND teklif_sayisi = 1 FROM v_ilan_listesi WHERE ilan_id = v_ilan));

    PERFORM pg_temp.hata_bekle('mezat_app teklifler tablosuna doğrudan yazamaz',
        format('INSERT INTO teklifler (ilan_id, kullanici_id, tutar) VALUES (%s, 5, 1000)', v_ilan), 'teklifler');
    PERFORM pg_temp.hata_bekle('mezat_app güncel fiyatı doğrudan değiştiremez',
        format('UPDATE ilanlar SET guncel_fiyat = 99999 WHERE ilan_id = %s', v_ilan), 'ilanlar');
    PERFORM pg_temp.hata_bekle('mezat_app logu silemez', 'DELETE FROM islem_loglari', 'islem_loglari');
END;
$$;
RESET ROLE;

ROLLBACK;
\echo Butun testler gecti.
