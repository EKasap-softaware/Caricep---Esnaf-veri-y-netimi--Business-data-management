# Langflow'u kurar, asistan akisini yukler, dener ve Caricep'e baglar.
# Kullanim: KSP2 klasorunde  powershell -ExecutionPolicy Bypass -File langflow\kur.ps1
param([string]$Adres = 'http://localhost:7870', [switch]$DockerAtla)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$klasor = $PSScriptRoot
$proje = Join-Path (Split-Path $klasor -Parent) 'ksp1'

function Dur($mesaj) { Write-Host "DURDU: $mesaj" -ForegroundColor Red; exit 1 }
function Istek($yontem, $yol, $govde, $basliklar = @{}) {
    $p = @{ Method = $yontem; Uri = "$Adres/api/v1/$yol"; Headers = $basliklar; TimeoutSec = 120; UseBasicParsing = $true }
    if ($govde) { $p.Body = [Text.Encoding]::UTF8.GetBytes($govde); $p.ContentType = 'application/json; charset=utf-8' }
    $r = Invoke-WebRequest @p
    # PowerShell 5 cevabi Turkce harfleri bozarak okuyabilir; UTF-8 olarak kendimiz cozuyoruz.
    return [Text.Encoding]::UTF8.GetString($r.RawContentStream.ToArray()) | ConvertFrom-Json
}

if (-not $DockerAtla) {
    if (-not (Get-Command docker -ErrorAction SilentlyContinue)) { Dur 'Docker bulunamadi. Docker Desktop kur, ac ve tekrar dene.' }
    $ErrorActionPreference = 'Continue'
    docker info *> $null
    if ($LASTEXITCODE -ne 0) { Dur 'Docker Desktop kapali. Ac, hazir olunca tekrar dene.' }
    $ErrorActionPreference = 'Stop'

    $env_dosya = Join-Path $klasor '.env'
    if (-not (Test-Path $env_dosya)) {
        $gizli = Read-Host 'Anthropic API anahtarini yapistir (ekranda gorunmez)' -AsSecureString
        $anahtar = (New-Object Net.NetworkCredential('', $gizli)).Password.Trim()
        if (-not $anahtar) { Dur 'Anahtar bos birakildi.' }
        [IO.File]::WriteAllText($env_dosya, "ANTHROPIC_API_KEY=$anahtar`n")
    }

    Write-Host '1/4 Langflow indiriliyor ve aciliyor (ilk sefer birkac dakika surebilir)...'
    $ErrorActionPreference = 'Continue'
    docker compose -f (Join-Path $klasor 'docker-compose.yml') up -d
    if ($LASTEXITCODE -ne 0) { Dur 'Docker Langflow''u acamadi. Yukaridaki hataya bak.' }
    $ErrorActionPreference = 'Stop'
}

$hazir = $false
foreach ($i in 1..100) {
    try { $null = Invoke-WebRequest "$Adres/health" -UseBasicParsing -TimeoutSec 3; $hazir = $true; break } catch { Start-Sleep 3 }
}
if (-not $hazir) { Dur "Langflow 5 dakikada acilmadi. Bak: docker compose -f langflow\docker-compose.yml logs" }

Write-Host '2/4 Asistan akisi yukleniyor...'
$key = (Istek POST 'api_key/' '{"name":"caricep"}').api_key
if (-not $key) { Dur 'Langflow anahtari alinamadi.' }
$h = @{ 'x-api-key' = $key }
$var = @(Istek GET 'flows/?get_all=true&header_flows=true' $null $h) | ForEach-Object { $_ } | Where-Object { $_.endpoint_name -eq 'caricep-asistan' }
if ($var) { Write-Host '    Akis zaten yuklu, dokunulmadi.' }
else { $null = Istek POST 'flows/' ([IO.File]::ReadAllText((Join-Path $klasor 'caricep-asistan.json'))) $h }

Write-Host '3/4 Yapay zeka deneniyor...'
$soru = @{ input_value = "BUG$([char]0xDC)N: 2026-12-23`nMESAJ: Ahmet'e 500 lira veresiye yaz"; input_type = 'chat'; output_type = 'chat'; session_id = [guid]::NewGuid().ToString('N') } | ConvertTo-Json
try { $cevap = (Istek POST 'run/caricep-asistan?stream=false' $soru $h).outputs[0].outputs[0].results.message.text }
catch { Dur "Yapay zeka cevap vermedi. API anahtarini kontrol et: langflow\.env dosyasini silip komutu tekrar calistir. ($($_.Exception.Message))" }
if ($cevap -notmatch '"niyet"\s*:\s*"satis"' -or $cevap -notmatch '500') { Dur "Beklenmeyen cevap: $cevap" }
Write-Host "    Anladi: $cevap"

Write-Host '4/4 Caricep''e baglaniyor...'
foreach ($a in @(@('Asistan:LangflowUrl', $Adres), @('Asistan:FlowId', 'caricep-asistan'), @('Asistan:ApiKey', $key))) {
    dotnet user-secrets set $a[0] $a[1] --project $proje | Out-Null
    if ($LASTEXITCODE -ne 0) { Dur 'Ayar yazilamadi (dotnet user-secrets).' }
}
Write-Host 'TAMAM. Projeyi Visual Studio''dan yeniden baslat, menude Asistan gorunur.' -ForegroundColor Green
Write-Host 'DIKKAT: localdeki proje canli veritabanina bagliysa onayladigin kayitlar canliya yazilir.' -ForegroundColor Yellow
