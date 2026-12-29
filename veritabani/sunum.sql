SELECT k.kullanici_id, k.ad, k.soyad, k.kullanici_adi, r.rol_adi,
       to_char(k.kayit_tarihi, 'DD.MM.YYYY HH24:MI:SS') AS kayit_tarihi,
       left(k.sifre_hash, 20) || '...' AS sifre_ozeti
  FROM kullanicilar k JOIN roller r USING (rol_id)
 ORDER BY k.kullanici_id DESC;

SELECT l.log_id, to_char(l.islem_tarihi, 'HH24:MI:SS') AS saat,
       l.tablo_adi, l.islem, l.kayit_id, k.kullanici_adi AS islemi_yapan,
       l.eski_veri ->> 'durum'       AS eski_durum, l.yeni_veri ->> 'durum'       AS yeni_durum,
       l.eski_veri ->> 'guncel_fiyat' AS eski_fiyat, l.yeni_veri ->> 'guncel_fiyat' AS yeni_fiyat
  FROM islem_loglari l LEFT JOIN kullanicilar k USING (kullanici_id)
 ORDER BY l.log_id DESC LIMIT 10;

SELECT i.ilan_id, i.baslik, i.durum, i.baslangic_fiyati, i.min_artis, i.guncel_fiyat, k.kullanici_adi AS satici
  FROM ilanlar i JOIN kullanicilar k ON k.kullanici_id = i.satici_id
 ORDER BY i.ilan_id DESC;

SELECT t.teklif_id, i.baslik, k.kullanici_adi AS teklif_veren, t.tutar,
       to_char(t.teklif_tarihi, 'DD.MM.YYYY HH24:MI:SS') AS teklif_tarihi
  FROM teklifler t JOIN ilanlar i USING (ilan_id) JOIN kullanicilar k ON k.kullanici_id = t.kullanici_id
 ORDER BY t.teklif_id DESC;

SELECT tgrelid::regclass::text AS tablo, tgname::text AS trigger_adi, tgfoid::regproc::text AS fonksiyon
  FROM pg_trigger WHERE NOT tgisinternal ORDER BY 1, 2;

UPDATE ilanlar SET baslangic_fiyati = 1 WHERE ilan_id = 1;

CALL teklif_ver(1, 4, 99999);

SELECT * FROM v_rapor_kategori_satis;
