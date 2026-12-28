-- Trigger fonksiyonları ve trigger'lar

-- ------------------------------------------------- 1) Güncel fiyat
-- Teklif eklenince, değişince ya da geri çekilince ilanın güncel fiyatını yeniler.
CREATE FUNCTION fn_guncel_fiyat_yenile() RETURNS trigger
LANGUAGE plpgsql AS $$
DECLARE
    v_ilan_id integer := COALESCE(NEW.ilan_id, OLD.ilan_id);
BEGIN
    UPDATE ilanlar i
       SET guncel_fiyat = COALESCE(
               (SELECT max(t.tutar) FROM teklifler t WHERE t.ilan_id = v_ilan_id),
               i.baslangic_fiyati)
     WHERE i.ilan_id = v_ilan_id;
    RETURN NULL;
END;
$$;

CREATE TRIGGER trg_teklif_guncel_fiyat
AFTER INSERT OR UPDATE OR DELETE ON teklifler
FOR EACH ROW EXECUTE FUNCTION fn_guncel_fiyat_yenile();

-- ------------------------------------------------- 2) İşlem logu
-- Trigger argümanı: tablonun birincil anahtar sütunu.
-- İşlemi yapan kullanıcıyı uygulama şöyle bildirir:
--   SELECT set_config('app.kullanici_id', '5', true);
-- SECURITY DEFINER: uygulama kullanıcısı log tablosuna doğrudan yazamaz.
CREATE FUNCTION fn_islem_logla() RETURNS trigger
LANGUAGE plpgsql SECURITY DEFINER SET search_path = public, pg_temp AS $$
DECLARE
    v_eski jsonb;
    v_yeni jsonb;
BEGIN
    IF TG_OP <> 'INSERT' THEN v_eski := to_jsonb(OLD); END IF;
    IF TG_OP <> 'DELETE' THEN v_yeni := to_jsonb(NEW); END IF;

    IF TG_OP = 'UPDATE' AND v_eski = v_yeni THEN
        RETURN NULL;
    END IF;

    INSERT INTO islem_loglari (kullanici_id, tablo_adi, kayit_id, islem, eski_veri, yeni_veri)
    VALUES (
        -- Kendi hesabını silen kullanıcıda yabancı anahtar hatası olmasın diye tablodan okunur.
        (SELECT kullanici_id FROM kullanicilar
          WHERE kullanici_id = NULLIF(current_setting('app.kullanici_id', true), '')::integer),
        TG_TABLE_NAME,
        (COALESCE(v_yeni, v_eski) ->> TG_ARGV[0])::integer,
        TG_OP,
        v_eski - 'sifre_hash',
        v_yeni - 'sifre_hash'
    );
    RETURN NULL;
END;
$$;

CREATE TRIGGER trg_log_kullanicilar AFTER INSERT OR UPDATE OR DELETE ON kullanicilar
FOR EACH ROW EXECUTE FUNCTION fn_islem_logla('kullanici_id');

CREATE TRIGGER trg_log_kategoriler AFTER INSERT OR UPDATE OR DELETE ON kategoriler
FOR EACH ROW EXECUTE FUNCTION fn_islem_logla('kategori_id');

CREATE TRIGGER trg_log_ilanlar AFTER INSERT OR UPDATE OR DELETE ON ilanlar
FOR EACH ROW EXECUTE FUNCTION fn_islem_logla('ilan_id');

CREATE TRIGGER trg_log_teklifler AFTER INSERT OR UPDATE OR DELETE ON teklifler
FOR EACH ROW EXECUTE FUNCTION fn_islem_logla('teklif_id');

CREATE TRIGGER trg_log_satislar AFTER INSERT OR UPDATE OR DELETE ON satislar
FOR EACH ROW EXECUTE FUNCTION fn_islem_logla('ilan_id');

-- ------------------------------------------------- 3) İlan kuralları
-- Yeni ilanda güncel fiyatı başlangıç fiyatına eşitler; onaya giren ilanın
-- içeriğinin karardan sonra değiştirilmesini engeller.
CREATE FUNCTION fn_ilan_kontrol() RETURNS trigger
LANGUAGE plpgsql AS $$
BEGIN
    IF TG_OP = 'INSERT' THEN
        NEW.guncel_fiyat := NEW.baslangic_fiyati;
        RETURN NEW;
    END IF;

    IF (NEW.kategori_id, NEW.baslik, NEW.aciklama, NEW.baslangic_fiyati, NEW.min_artis, NEW.bitis_tarihi)
       IS DISTINCT FROM
       (OLD.kategori_id, OLD.baslik, OLD.aciklama, OLD.baslangic_fiyati, OLD.min_artis, OLD.bitis_tarihi)
    THEN
        IF OLD.durum <> 'beklemede' THEN
            RAISE EXCEPTION 'Yalnızca onay bekleyen ilanlar düzenlenebilir.';
        END IF;
        NEW.guncel_fiyat := NEW.baslangic_fiyati;
    END IF;
    RETURN NEW;
END;
$$;

CREATE TRIGGER trg_ilan_kontrol
BEFORE INSERT OR UPDATE ON ilanlar
FOR EACH ROW EXECUTE FUNCTION fn_ilan_kontrol();
