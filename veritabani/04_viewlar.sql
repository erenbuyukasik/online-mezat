-- Listeleme ve rapor view'ları

-- İlan kartları, arama ve detay sayfası için
CREATE VIEW v_ilan_listesi AS
SELECT i.ilan_id,
       i.baslik,
       i.aciklama,
       i.durum,
       i.red_nedeni,
       i.baslangic_fiyati,
       i.min_artis,
       i.guncel_fiyat,
       i.olusturma_tarihi,
       i.karar_tarihi,
       i.bitis_tarihi,
       i.kategori_id,
       k.kategori_adi,
       k.ust_kategori_id,
       i.satici_id,
       s.kullanici_adi AS satici,
       g.dosya_yolu    AS kapak_gorseli,
       (SELECT count(*) FROM teklifler t WHERE t.ilan_id = i.ilan_id) AS teklif_sayisi
  FROM ilanlar i
  JOIN kategoriler k  ON k.kategori_id = i.kategori_id
  JOIN kullanicilar s ON s.kullanici_id = i.satici_id
  LEFT JOIN ilan_gorselleri g ON g.ilan_id = i.ilan_id AND g.sira_no = 1;

-- Satışların alıcı, satıcı ve tutar bilgisiyle tam hali
CREATE VIEW v_satis_detay AS
SELECT s.ilan_id,
       i.baslik,
       i.kategori_id,
       i.satici_id,
       sa.kullanici_adi AS satici,
       t.kullanici_id   AS alici_id,
       al.kullanici_adi AS alici,
       i.baslangic_fiyati,
       t.tutar          AS satis_tutari,
       s.satis_tarihi
  FROM satislar s
  JOIN ilanlar i       ON i.ilan_id = s.ilan_id
  JOIN teklifler t     ON t.teklif_id = s.teklif_id
  JOIN kullanicilar sa ON sa.kullanici_id = i.satici_id
  JOIN kullanicilar al ON al.kullanici_id = t.kullanici_id;

-- Rapor 1: kategoriye göre satışlar (satışı olmayan kategoriler de görünür)
CREATE VIEW v_rapor_kategori_satis AS
SELECT k.kategori_id,
       u.kategori_adi AS ust_kategori,
       k.kategori_adi,
       count(i.ilan_id)                        AS ilan_sayisi,
       count(d.ilan_id)                        AS satis_sayisi,
       COALESCE(sum(d.satis_tutari), 0)        AS toplam_ciro,
       COALESCE(round(avg(d.satis_tutari), 2), 0) AS ortalama_satis
  FROM kategoriler k
  LEFT JOIN kategoriler u   ON u.kategori_id = k.ust_kategori_id
  LEFT JOIN ilanlar i       ON i.kategori_id = k.kategori_id
  LEFT JOIN v_satis_detay d ON d.ilan_id = i.ilan_id
 GROUP BY k.kategori_id, u.kategori_adi, k.kategori_adi;

-- Rapor 2: en çok teklif alan ilanlar
CREATE VIEW v_rapor_en_cok_teklif AS
SELECT i.ilan_id,
       i.baslik,
       k.kategori_adi,
       i.durum,
       count(*)                       AS teklif_sayisi,
       count(DISTINCT t.kullanici_id) AS teklif_veren_sayisi,
       i.baslangic_fiyati,
       i.guncel_fiyat,
       round((i.guncel_fiyat - i.baslangic_fiyati) * 100 / i.baslangic_fiyati, 1) AS artis_yuzdesi
  FROM ilanlar i
  JOIN kategoriler k ON k.kategori_id = i.kategori_id
  JOIN teklifler t   ON t.ilan_id = i.ilan_id
 GROUP BY i.ilan_id, k.kategori_adi;

-- Rapor 3: aylık satışlar
CREATE VIEW v_rapor_aylik_satis AS
SELECT date_trunc('month', satis_tarihi AT TIME ZONE 'Europe/Istanbul')::date AS ay,
       count(*)          AS satis_sayisi,
       sum(satis_tutari) AS toplam_ciro
  FROM v_satis_detay
 GROUP BY 1;
