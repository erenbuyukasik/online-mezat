-- İlk veriler. Boş veritabanında çalıştırılır; kimlikler 1'den sırayla verilir.
-- Tarihler kurulum anına göredir, böylece demo her zaman canlı mezat içerir.

INSERT INTO roller (rol_adi) VALUES ('Admin'), ('Moderatör'), ('Üye');  -- 1, 2, 3

-- Tüm örnek hesapların şifresi: Mezat123!
INSERT INTO kullanicilar (rol_id, ad, soyad, kullanici_adi, eposta, sifre_hash, telefon, kayit_tarihi)
SELECT v.rol_id, v.ad, v.soyad, v.kadi, v.kadi || '@example.com',
       crypt('Mezat123!', gen_salt('bf', 11)), v.telefon, now() - v.gun * interval '1 day'
  FROM (VALUES
    ( 1, 1, 'Sistem', 'Yöneticisi', 'admin',      NULL,          200),
    ( 2, 2, 'Derya',  'Aksoy',      'moderator1', NULL,          190),
    ( 3, 2, 'Onur',   'Kılıç',      'moderator2', NULL,          190),
    ( 4, 3, 'Ayşe',   'Yılmaz',     'ayse',       '05550000001', 180),
    ( 5, 3, 'Mehmet', 'Demir',      'mehmet',     '05550000002', 175),
    ( 6, 3, 'Zeynep', 'Şahin',      'zeynep',     '05550000003', 160),
    ( 7, 3, 'Can',    'Öztürk',     'can',        '05550000004', 150),
    ( 8, 3, 'Elif',   'Çelik',      'elif',       '05550000005', 140),
    ( 9, 3, 'Burak',  'Aydın',      'burak',      NULL,          120),
    (10, 3, 'Selin',  'Koç',        'selin',      NULL,           60)
  ) AS v (sira, rol_id, ad, soyad, kadi, telefon, gun)
 ORDER BY v.sira;

INSERT INTO kategoriler (ust_kategori_id, kategori_adi, aciklama) VALUES
    (NULL, 'Elektronik',      'Telefon, bilgisayar ve ses sistemleri'),   -- 1
    (NULL, 'Koleksiyon',      'Biriktirilen ve az bulunan parçalar'),     -- 2
    (NULL, 'Sanat ve Antika', 'Tablolar ve eski eşyalar'),                -- 3
    (NULL, 'Ev ve Yaşam',     'Mobilya ve ev eşyaları');                  -- 4
INSERT INTO kategoriler (ust_kategori_id, kategori_adi) VALUES
    (1, 'Telefon'),          -- 5
    (1, 'Bilgisayar'),       -- 6
    (1, 'Ses Sistemleri'),   -- 7
    (2, 'Saat'),             -- 8
    (2, 'Pul ve Para'),      -- 9
    (2, 'Plak'),             -- 10
    (3, 'Tablo'),            -- 11
    (3, 'Antika Eşya'),      -- 12
    (4, 'Mobilya'),          -- 13
    (4, 'Mutfak');           -- 14

-- acilis / bitis: kurulum anına göre gün
INSERT INTO ilanlar (satici_id, kategori_id, baslik, aciklama, baslangic_fiyati, min_artis,
                     durum, moderator_id, red_nedeni, olusturma_tarihi, karar_tarihi, bitis_tarihi)
SELECT v.satici, v.kategori, v.baslik, v.aciklama, v.fiyat, v.artis, v.durum, v.moderator, v.red,
       now() + v.acilis * interval '1 day',
       CASE WHEN v.moderator IS NOT NULL THEN now() + v.acilis * interval '1 day' + interval '3 hours' END,
       now() + v.bitis * interval '1 day'
  FROM (VALUES
    -- Süresi dolmuş mezatlar: aşağıda prosedürle kapatılır
    ( 1, 4,  8, 'Seiko 5 otomatik kol saati',     '1980''lerden, çalışır durumda. Camında hafif çizik var.',        1500,  50, 'aktif', 2, NULL, -100, -93),
    ( 2, 5,  6, 'ThinkPad X220 dizüstü',          'i5 işlemci, 8 GB bellek, 256 GB SSD. Bataryası yenilendi.',      3000, 100, 'aktif', 2, NULL,  -80, -73),
    ( 3, 6, 10, 'Barış Manço 2023 plak',          'İlk baskı, kapağı temiz, plakta çizik yok.',                     800,  25, 'aktif', 3, NULL,  -65, -58),
    ( 4, 4, 11, 'Yağlı boya Boğaz manzarası',     'Tuval üzerine yağlı boya, 50x70 cm, çerçeveli.',                 2500, 100, 'aktif', 2, NULL,  -50, -43),
    ( 5, 7,  9, 'Cumhuriyet dönemi pul seti',     '1930-1950 arası 48 pul, albümüyle birlikte.',                    600,  20, 'aktif', 3, NULL,  -40, -33),
    ( 6, 8, 13, 'Ceviz çalışma masası',           'Masif ceviz, üç çekmeceli. Elden teslim edilir.',                4000, 200, 'aktif', 3, NULL,  -30, -23),
    ( 7, 5,  7, 'Pioneer SX-450 amfi',            '1970''ler, bakımı yapıldı, tüm girişleri çalışıyor.',            5000, 250, 'aktif', 2, NULL,  -20, -13),
    ( 8, 6, 12, 'Bakır semaver',                  'Kalaylı, el işçiliği. Musluğu sağlam.',                          1200,  50, 'aktif', 2, NULL,  -15,  -5),
    -- Süren mezatlar
    ( 9, 4,  5, 'iPhone 13 128 GB',               'Kutusu ve faturası var, batarya sağlığı %87.',                  15000, 250, 'aktif', 2, NULL,   -4,   3),
    (10, 6,  8, 'Serkisof cep saati',             'Demiryolu serisi, kapağı işlemeli, çalışıyor.',                  2200, 100, 'aktif', 3, NULL,   -3,   2),
    (11, 7,  7, 'Marshall Emberton hoparlör',     'Bir yıllık, garantisi devam ediyor.',                            2800,  50, 'aktif', 2, NULL,   -2,   5),
    (12, 8, 11, 'Suluboya İstanbul silueti',      'İmzalı, 35x50 cm, paspartulu.',                                   900,  50, 'aktif', 3, NULL,   -2,   6),
    (13, 5, 14, 'Döküm tencere seti',             'Üç parça, az kullanılmış.',                                      1800,  50, 'aktif', 3, NULL,   -1,   7),
    -- Onay bekleyenler
    (14, 9,  6, 'Mekanik klavye',                 'Kahverengi switch, Türkçe Q, kutulu.',                           1100,  50, 'beklemede', NULL, NULL, -0.5, 7),
    (15, 10, 10, 'Zeki Müren plak koleksiyonu',   'Toplam 12 adet 45''lik, listesi istenirse gönderilir.',          2000, 100, 'beklemede', NULL, NULL, -0.2, 9),
    -- Reddedilen
    (16, 9, 12, 'Eski sikke, kazıdan çıkma',      'Tarlada bulundu.',                                               5000, 500, 'reddedildi', 2,
         'Kültür varlığı niteliğindeki eserler sitede satılamaz.', -6, 4)
  ) AS v (sira, satici, kategori, baslik, aciklama, fiyat, artis, durum, moderator, red, acilis, bitis)
 ORDER BY v.sira;

INSERT INTO ilan_gorselleri (ilan_id, sira_no, dosya_yolu)
SELECT ilan_id, 1, '/img/ornek/ilan-' || ilan_id || '.webp' FROM ilanlar;

-- Geçmiş tarihli teklifler: teklif_ver süresi dolmuş ilanı reddettiği için doğrudan eklenir.
-- saat: mezat bitişinden kaç saat önce verildiği
INSERT INTO teklifler (ilan_id, kullanici_id, tutar, teklif_tarihi)
SELECT v.ilan, v.kullanici, v.tutar, i.bitis_tarihi - v.saat * interval '1 hour'
  FROM (VALUES
    (1, 5, 1500, 120), (1, 7, 1600, 90), (1, 5, 1750, 40), (1, 8, 1900, 2),
    (2, 4, 3000, 100), (2, 9, 3200, 60), (2, 4, 3500, 5),
    (3, 7,  800, 130), (3, 8,  850, 110), (3, 9, 900, 70), (3, 7, 1000, 30), (3, 8, 1150, 1),
    (4, 8, 2500,  80), (4, 6, 2700, 12),
    (5, 4,  600,  50), (5, 6,  640, 20),
    (6, 5, 4000,  60), (6, 9, 4400, 30), (6, 5, 4800, 3),
    (7, 7, 5000, 140), (7, 8, 5250, 100), (7, 4, 5500, 50), (7, 7, 6000, 10)
    -- 8 numaralı ilana teklif gelmedi
  ) AS v (ilan, kullanici, tutar, saat)
  JOIN ilanlar i ON i.ilan_id = v.ilan
 ORDER BY v.ilan, v.tutar;

DO $$
DECLARE
    v_kapatilan integer;
BEGIN
    CALL suresi_dolan_mezatlari_kapat(v_kapatilan);
END;
$$;

-- Prosedür satış tarihine şu anı yazar; örnek satışlar mezatların bittiği güne taşınır.
UPDATE satislar s SET satis_tarihi = i.bitis_tarihi FROM ilanlar i WHERE i.ilan_id = s.ilan_id;

-- Süren mezatlara teklifler
DO $$
DECLARE
    v_id integer;
BEGIN
    CALL teklif_ver( 9, 5, 15000, v_id);
    CALL teklif_ver( 9, 7, 15500, v_id);
    CALL teklif_ver( 9, 8, 16000, v_id);
    CALL teklif_ver( 9, 5, 16500, v_id);
    CALL teklif_ver(10, 4,  2200, v_id);
    CALL teklif_ver(10, 9,  2400, v_id);
    CALL teklif_ver(11, 6,  2800, v_id);
    CALL teklif_ver(11, 10, 2900, v_id);
    CALL teklif_ver(11, 6,  3000, v_id);
    CALL teklif_ver(12, 4,   900, v_id);
END;
$$;

INSERT INTO favoriler (kullanici_id, ilan_id) VALUES
    (4, 10), (4, 12), (5, 9), (6, 11), (7, 9), (8, 9), (9, 10), (10, 11), (10, 13);
