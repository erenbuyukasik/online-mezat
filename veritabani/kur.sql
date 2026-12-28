-- Veritabanını sıfırdan kurar. mezat_db zaten varsa hiçbir şeyi değiştirmeden durur.
-- Yeniden kurmak için önce (tüm veriler silinir):  DROP DATABASE mezat_db;
\set ON_ERROR_STOP on
\encoding UTF8

-- Türkçe sıralama (ç, ğ, ı, ö, ş, ü) için ICU tr-TR kullanılır.
CREATE DATABASE mezat_db
    TEMPLATE template0 ENCODING 'UTF8' LOCALE_PROVIDER icu ICU_LOCALE 'tr-TR';

\connect mezat_db
-- \connect, dil kodlamasını terminalinkine (WIN1254) döndürür; yeniden ayarlanır.
\encoding UTF8
\set QUIET on
BEGIN;
\ir 01_tablolar.sql
\ir 02_triggerlar.sql
\ir 03_prosedurler.sql
\ir 04_viewlar.sql
\ir 05_ilk_veriler.sql
\ir 06_yetkiler.sql
COMMIT;
\echo Kurulum tamamlandi: mezat_db
