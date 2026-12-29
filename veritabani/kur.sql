\set ON_ERROR_STOP on
\encoding UTF8

CREATE DATABASE mezat_db
    TEMPLATE template0 ENCODING 'UTF8' LOCALE_PROVIDER icu ICU_LOCALE 'tr-TR';

\connect mezat_db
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
