-- Saklı yordamlar (stored procedure)
--
-- Teklif ve karar işlemleri yalnızca bu prosedürlerle yapılır. SECURITY DEFINER
-- sayesinde uygulama kullanıcısının teklifler tablosuna doğrudan yazma yetkisi
-- olması gerekmez; kurallar atlanamaz.
--
-- Hepsi önce ilan satırını FOR UPDATE ile kilitler. Aynı ilana aynı anda gelen
-- işlemler sıraya girer. Süre kontrolünde clock_timestamp() kullanılır, çünkü
-- now() transaction'ın başladığı anı verir ve kilit beklenirken geçen süreyi görmez.

-- Kullanıcı aktif mi ve istenen rollerden birine sahip mi?
CREATE FUNCTION fn_rol_kontrol(p_kullanici_id integer, VARIADIC p_roller text[]) RETURNS void
LANGUAGE plpgsql STABLE AS $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
          FROM kullanicilar k JOIN roller r USING (rol_id)
         WHERE k.kullanici_id = p_kullanici_id
           AND k.aktif
           AND r.rol_adi = ANY (p_roller)
    ) THEN
        RAISE EXCEPTION 'Bu işlem için yetkiniz yok.';
    END IF;
END;
$$;

-- İlanı kilitler, teklife açık değilse hata verir.
CREATE FUNCTION fn_acik_ilan_kilitle(p_ilan_id integer) RETURNS ilanlar
LANGUAGE plpgsql AS $$
DECLARE
    v_ilan ilanlar;
BEGIN
    SELECT * INTO v_ilan FROM ilanlar WHERE ilan_id = p_ilan_id FOR UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'İlan bulunamadı.';
    ELSIF v_ilan.durum <> 'aktif' THEN
        RAISE EXCEPTION 'Bu ilan teklife açık değil.';
    ELSIF v_ilan.bitis_tarihi <= clock_timestamp() THEN
        RAISE EXCEPTION 'Bu mezatın süresi doldu.';
    END IF;
    RETURN v_ilan;
END;
$$;

-- ------------------------------------------------------- Teklif verme
CREATE PROCEDURE teklif_ver(
    p_ilan_id integer, p_kullanici_id integer, p_tutar numeric, INOUT p_teklif_id integer DEFAULT NULL)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = public, pg_temp AS $$
DECLARE
    v_ilan      ilanlar;
    v_lider_id  integer;
    v_en_az     numeric;
BEGIN
    PERFORM fn_rol_kontrol(p_kullanici_id, 'Üye');
    v_ilan := fn_acik_ilan_kilitle(p_ilan_id);

    IF v_ilan.satici_id = p_kullanici_id THEN
        RAISE EXCEPTION 'Kendi ilanınıza teklif veremezsiniz.';
    END IF;

    SELECT kullanici_id INTO v_lider_id
      FROM teklifler WHERE ilan_id = p_ilan_id ORDER BY tutar DESC LIMIT 1;

    IF v_lider_id = p_kullanici_id THEN
        RAISE EXCEPTION 'En yüksek teklif zaten sizin. Artırmak için teklifinizi güncelleyin.';
    END IF;

    -- İlk teklif başlangıç fiyatından verilebilir.
    v_en_az := v_ilan.guncel_fiyat + CASE WHEN v_lider_id IS NULL THEN 0 ELSE v_ilan.min_artis END;
    IF p_tutar IS NULL OR p_tutar < v_en_az THEN
        RAISE EXCEPTION 'Teklif en az % TL olmalıdır.', v_en_az;
    END IF;

    INSERT INTO teklifler (ilan_id, kullanici_id, tutar, teklif_tarihi)
    VALUES (p_ilan_id, p_kullanici_id, p_tutar, clock_timestamp())
    RETURNING teklif_id INTO p_teklif_id;
END;
$$;

-- ------------------------------------------------- Teklifi yükseltme
CREATE PROCEDURE teklif_guncelle(p_teklif_id integer, p_kullanici_id integer, p_yeni_tutar numeric)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = public, pg_temp AS $$
DECLARE
    v_ilan     ilanlar;
    v_ilan_id  integer;
    v_en_az    numeric;
BEGIN
    PERFORM fn_rol_kontrol(p_kullanici_id, 'Üye');

    SELECT ilan_id INTO v_ilan_id
      FROM teklifler WHERE teklif_id = p_teklif_id AND kullanici_id = p_kullanici_id;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Teklif bulunamadı.';
    END IF;

    v_ilan  := fn_acik_ilan_kilitle(v_ilan_id);
    v_en_az := v_ilan.guncel_fiyat + v_ilan.min_artis;
    IF p_yeni_tutar IS NULL OR p_yeni_tutar < v_en_az THEN
        RAISE EXCEPTION 'Yeni tutar en az % TL olmalıdır.', v_en_az;
    END IF;

    UPDATE teklifler
       SET tutar = p_yeni_tutar, teklif_tarihi = clock_timestamp()
     WHERE teklif_id = p_teklif_id;
    IF NOT FOUND THEN  -- kilit beklenirken geri çekilmiş olabilir
        RAISE EXCEPTION 'Teklif bulunamadı.';
    END IF;
END;
$$;

-- ----------------------------------------------- Teklifi geri çekme
CREATE PROCEDURE teklif_geri_cek(p_teklif_id integer, p_kullanici_id integer)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = public, pg_temp AS $$
DECLARE
    v_ilan_id integer;
BEGIN
    PERFORM fn_rol_kontrol(p_kullanici_id, 'Üye');

    SELECT ilan_id INTO v_ilan_id
      FROM teklifler WHERE teklif_id = p_teklif_id AND kullanici_id = p_kullanici_id;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Teklif bulunamadı.';
    END IF;

    PERFORM fn_acik_ilan_kilitle(v_ilan_id);
    DELETE FROM teklifler WHERE teklif_id = p_teklif_id;
END;
$$;

-- --------------------------------------------- Moderatör onayı / reddi
CREATE PROCEDURE ilan_karar_ver(
    p_ilan_id integer, p_moderator_id integer, p_onay boolean, p_red_nedeni varchar DEFAULT NULL)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = public, pg_temp AS $$
DECLARE
    v_ilan ilanlar;
BEGIN
    PERFORM fn_rol_kontrol(p_moderator_id, 'Moderatör', 'Admin');

    SELECT * INTO v_ilan FROM ilanlar WHERE ilan_id = p_ilan_id FOR UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'İlan bulunamadı.';
    ELSIF v_ilan.durum <> 'beklemede' THEN
        RAISE EXCEPTION 'Bu ilan için zaten karar verilmiş.';
    ELSIF p_onay IS NULL THEN
        RAISE EXCEPTION 'Onay ya da ret seçilmelidir.';
    ELSIF p_onay AND v_ilan.bitis_tarihi <= clock_timestamp() THEN
        RAISE EXCEPTION 'Bitiş tarihi geçmiş ilan onaylanamaz.';
    ELSIF NOT p_onay AND COALESCE(trim(p_red_nedeni), '') = '' THEN
        RAISE EXCEPTION 'Ret nedeni yazılmalıdır.';
    END IF;

    UPDATE ilanlar
       SET durum        = CASE WHEN p_onay THEN 'aktif' ELSE 'reddedildi' END,
           red_nedeni   = CASE WHEN p_onay THEN NULL ELSE trim(p_red_nedeni) END,
           moderator_id = p_moderator_id,
           karar_tarihi = clock_timestamp()
     WHERE ilan_id = p_ilan_id;
END;
$$;

-- ------------------------------------------- Yayındaki ilanı iptal etme
CREATE PROCEDURE ilan_iptal_et(p_ilan_id integer, p_yetkili_id integer)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = public, pg_temp AS $$
BEGIN
    PERFORM fn_rol_kontrol(p_yetkili_id, 'Moderatör', 'Admin');

    UPDATE ilanlar
       SET durum = 'iptal', moderator_id = p_yetkili_id, karar_tarihi = clock_timestamp()
     WHERE ilan_id = p_ilan_id AND durum IN ('beklemede', 'aktif');
    IF NOT FOUND THEN
        RAISE EXCEPTION 'İlan bulunamadı ya da iptal edilebilir durumda değil.';
    END IF;
END;
$$;

-- ------------------------------------- Süresi dolan mezatları kapatma
-- Uygulama 10 saniyede bir çağırır. SKIP LOCKED: o anda işlem gören ilan
-- beklenmez, bir sonraki çağrıda kapatılır.
CREATE PROCEDURE suresi_dolan_mezatlari_kapat(INOUT p_kapatilan integer DEFAULT 0)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = public, pg_temp AS $$
DECLARE
    v_ilan_id    integer;
    v_teklif_id  integer;
BEGIN
    p_kapatilan := 0;
    FOR v_ilan_id IN
        SELECT ilan_id FROM ilanlar
         WHERE durum = 'aktif' AND bitis_tarihi <= clock_timestamp()
         ORDER BY bitis_tarihi
           FOR UPDATE SKIP LOCKED
    LOOP
        SELECT teklif_id INTO v_teklif_id
          FROM teklifler WHERE ilan_id = v_ilan_id ORDER BY tutar DESC LIMIT 1;

        IF FOUND THEN
            INSERT INTO satislar (ilan_id, teklif_id) VALUES (v_ilan_id, v_teklif_id);
            UPDATE ilanlar SET durum = 'satildi' WHERE ilan_id = v_ilan_id;
        ELSE
            UPDATE ilanlar SET durum = 'satilmadi' WHERE ilan_id = v_ilan_id;
        END IF;
        p_kapatilan := p_kapatilan + 1;
    END LOOP;
END;
$$;
