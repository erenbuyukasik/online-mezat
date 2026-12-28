-- Uygulamanın bağlandığı sınırlı yetkili kullanıcı.
-- Şifresi burada yazmaz; kurulumdan sonra elle verilir:  \password mezat_app

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'mezat_app') THEN
        CREATE ROLE mezat_app LOGIN;
    END IF;
END;
$$;

GRANT USAGE ON SCHEMA public TO mezat_app;
GRANT SELECT ON ALL TABLES IN SCHEMA public TO mezat_app;

GRANT INSERT, UPDATE, DELETE ON kullanicilar, kategoriler, ilan_gorselleri, favoriler TO mezat_app;

-- İlanın durumu ve güncel fiyatı doğrudan değiştirilemez; yalnızca prosedür ve trigger değiştirir.
GRANT DELETE ON ilanlar TO mezat_app;
GRANT INSERT (satici_id, kategori_id, baslik, aciklama, baslangic_fiyati, min_artis, bitis_tarihi) ON ilanlar TO mezat_app;
GRANT UPDATE (kategori_id, baslik, aciklama, baslangic_fiyati, min_artis, bitis_tarihi) ON ilanlar TO mezat_app;

-- teklifler, satislar, islem_loglari ve roller: yalnızca okuma.

-- Fonksiyon ve prosedürler varsayılan olarak herkese açıktır; önce kapatılır.
REVOKE EXECUTE ON ALL ROUTINES IN SCHEMA public FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE
    teklif_ver, teklif_guncelle, teklif_geri_cek,
    ilan_karar_ver, ilan_iptal_et, suresi_dolan_mezatlari_kapat
TO mezat_app;
