<#
.SYNOPSIS
    Cong HIEU NANG DataTable 60 fps tren CI Linux (`BR-08`, `D-360` (2), WP-45/U45-4).

.DESCRIPTION
    Chay Playwright Chromium headless voi harness story (`e2e/visual/playwright.story.config.ts`),
    loc dung ca perf (`perf.*60fps`), roi doc bao cao `.run/perf-story-patterns-summary.json`:

      * file PHAI MOI hon luc bat dau (khong doc bao cao cu);
      * `tatCaDat === true` va >= 2 story;
      * moi story in p95/median/max/frames; p95 > 16,7 ms => exit 1.

    NGU NGHIA EXIT:
      * 0 = dat (moi story p95 <= 16,7 ms)
      * 1 = p95 vuot 16,7 ms, hoac file bao cao thieu/cu, hoac < 2 story
      * 2 = thieu `packages/ui/storybook-static` hoac Playwright/Chromium (loi moi truong)

    WINDOWS: `BO QUA` + exit 0 (`D-360` (2): do tren CI Linux; `D-335`).
    🔒 KHONG noi nguong p95: 16,7 ms la hop dong cua `D-360` (2).
#>
[CmdletBinding()]
param(
    [string]$GocRepo = '',
    [double]$NguongP95Ms = 16.7,
    [int]$SoStoryToiThieu = 2
)

$ErrorActionPreference = 'Stop'

. (Join-Path $PSScriptRoot 'nen-tang.ps1')

$goc = if ($GocRepo -ne '') { $GocRepo } else { $script:GocRepo }
$admin = Join-Path $goc 'apps/admin-web'
$storybook = Join-Path $goc 'packages/ui/storybook-static'
$tepBaoCao = Join-Path $admin 'e2e/visual/.run/perf-story-patterns-summary.json'

if ($script:LaWindows) {
    Write-Output '⚠️ BỎ QUA (Windows — đo trên CI Linux, D-360 ②/D-335)'
    exit 0
}

if (-not (Test-Path $storybook)) {
    Write-Output 'KHONG DO DUOC HIEU NANG (exit 2): thieu packages/ui/storybook-static (chay build-storybook truoc).'
    exit 2
}

if (-not (Test-Path (Join-Path $admin 'node_modules/@playwright/test'))) {
    Write-Output 'KHONG DO DUOC HIEU NANG (exit 2): thieu Playwright (@playwright/test) trong apps/admin-web.'
    exit 2
}

$thuMucTam = Join-Path $goc 'tools/_tam-kiem'
New-Item -ItemType Directory -Force -Path $thuMucTam | Out-Null
$tepLog = Join-Path $thuMucTam ('perf-datatable-' + [Guid]::NewGuid().ToString('N') + '.log')

$batDau = [DateTime]::UtcNow

Push-Location $admin
$loiCatch = ''
try {
    & pnpm exec playwright test -c e2e/visual/playwright.story.config.ts --grep 'perf.*60fps' *> $tepLog
    $ma = $LASTEXITCODE
}
catch {
    $ma = -1
    $loiCatch = $_.Exception.Message
}
finally {
    Pop-Location
}

if ($ma -eq -1) {
    Write-Output ("KHONG CHAY DUOC PLAYWRIGHT (exit 2): {0}" -f $loiCatch)
    exit 2
}

$logNoiDung = if (Test-Path $tepLog) { Get-Content $tepLog -Raw -ErrorAction SilentlyContinue } else { '' }
$loiMoiTruong = ($logNoiDung -match 'Executable doesn''t exist|Please run the following command|browserType\.launch|Cannot find module|No tests found')

if ($ma -ne 0 -and $loiMoiTruong) {
    Write-Output 'KHONG DO DUOC HIEU NANG (exit 2): Playwright/Chromium thieu hoac harness khong chay duoc.'
    ($logNoiDung -split "`n" | Select-Object -Last 20) | ForEach-Object { Write-Output ("   {0}" -f $_.TrimEnd()) }
    Remove-Item $tepLog -Force -ErrorAction SilentlyContinue
    exit 2
}

if (-not (Test-Path $tepBaoCao)) {
    Write-Output 'HIEU NANG DATATABLE DO (exit 1): KHONG thay file bao cao perf-story-patterns-summary.json.'
    ($logNoiDung -split "`n" | Select-Object -Last 20) | ForEach-Object { Write-Output ("   {0}" -f $_.TrimEnd()) }
    Remove-Item $tepLog -Force -ErrorAction SilentlyContinue
    exit 1
}

# 🔒 File phai MOI hon luc bat dau (tranh doc bao cao cu — bai hoc "phep do khong chay ma bao DAT").
$mtime = (Get-Item $tepBaoCao).LastWriteTimeUtc
if ($mtime -lt $batDau.AddSeconds(-2)) {
    Write-Output ("HIEU NANG DATATABLE DO (exit 1): bao cao CU (mtime {0:o} < bat dau {1:o})." -f $mtime, $batDau)
    Remove-Item $tepLog -Force -ErrorAction SilentlyContinue
    exit 1
}

try {
    $bao = Get-Content $tepBaoCao -Raw | ConvertFrom-Json
}
catch {
    Write-Output ("HIEU NANG DATATABLE DO (exit 1): khong parse duoc bao cao: {0}" -f $_.Exception.Message)
    Remove-Item $tepLog -Force -ErrorAction SilentlyContinue
    exit 1
}

$stories = @($bao.stories)
Write-Output ''
Write-Output ("  perf story ({0} story · nguong p95 <= {1} ms · tatCaDat={2})" -f $stories.Count, $NguongP95Ms, $bao.tatCaDat)
Write-Output '  ------------------------------'

$vuot = $false
foreach ($s in $stories) {
    $p95 = [double]$s.p95
    $nhan = if ($p95 -gt $NguongP95Ms) { 'VUOT' } else { 'dat' }
    if ($p95 -gt $NguongP95Ms) { $vuot = $true }
    Write-Output ("  {0,-40} p95={1,6:N2} median={2,6:N2} max={3,6:N2} frames={4,4} [{5}]" -f $s.id, $p95, [double]$s.median, [double]$s.max, $s.frames, $nhan)
}

if ($stories.Count -lt $SoStoryToiThieu) {
    Write-Output ("HIEU NANG DATATABLE DO (exit 1): chi co {0} story, can >= {1}." -f $stories.Count, $SoStoryToiThieu)
    Remove-Item $tepLog -Force -ErrorAction SilentlyContinue
    exit 1
}

if ($bao.tatCaDat -ne $true -or $vuot -or $ma -ne 0) {
    Write-Output ''
    Write-Output 'HIEU NANG DATATABLE DO (exit 1): co story p95 > 16,7 ms (KHONG noi nguong — D-360 (2)).'
    Remove-Item $tepLog -Force -ErrorAction SilentlyContinue
    exit 1
}

Write-Output ''
Write-Output ("HIEU NANG DATATABLE DAT: {0}/{0} story p95 <= {1} ms." -f $stories.Count, $NguongP95Ms)
Remove-Item $tepLog -Force -ErrorAction SilentlyContinue
exit 0
