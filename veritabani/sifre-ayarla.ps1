# mezat_app veritabanı kullanıcısına rastgele bir şifre verir ve uygulamaya tanıtır.
# postgres şifresini yalnızca psql sorar; bu betik onu görmez ve saklamaz.
# Üretilen şifre proje klasörüne değil, Windows kullanıcı profilindeki user-secrets'a yazılır.
param(
    [string]$Psql   = "C:\Program Files\PostgreSQL\18\bin\psql.exe",
    [string]$Sunucu = "localhost",
    [int]$Port      = 5432
)
$ErrorActionPreference = "Stop"
$OutputEncoding = [Text.Encoding]::ASCII

$bayt = New-Object byte[] 24
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bayt)
$rng.Dispose()
$sifre = -join ($bayt | ForEach-Object { $_.ToString("x2") })

"ALTER ROLE mezat_app PASSWORD '$sifre';" |
    & $Psql -h $Sunucu -p $Port -U postgres -d mezat_db -q -v ON_ERROR_STOP=1 -f -
if ($LASTEXITCODE -ne 0) { Write-Host "Şifre ayarlanamadı."; exit 1 }

dotnet user-secrets set "Mezat:DbSifre" $sifre --project "$PSScriptRoot\..\MezatWeb" | Out-Null
if ($LASTEXITCODE -ne 0) { Write-Host "Şifre uygulamaya kaydedilemedi."; exit 1 }

Write-Host "Tamam: uygulama veritabanına bağlanabilir."
