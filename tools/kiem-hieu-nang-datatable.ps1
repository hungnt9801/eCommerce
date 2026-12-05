<#
.SYNOPSIS
    Cong HIEU NANG DataTable 60 fps tren CI Linux (`BR-08`, `D-414`, WP-52/U52-b4).

.DESCRIPTION
    Chay Playwright Chromium headless voi harness story (`e2e/visual/playwright.story.config.ts`),
    loc dung ca perf (`perf.*60fps`), roi doc bao cao `.run/perf-story-patterns-summary.json`:

      * file PHAI MOI hon luc bat dau (khong doc bao cao cu);
      * `tatCaDat === true` va >= 2 story;
      * moi story PHAI co `median <= 16,7 ms` VA `max <= 25 ms`; p95 van in ra nhung KHONG quyet dinh.

    `D-414` (nguoi chot, 05/12/2026) thay tieu chi cu *"p95 <= 16,7 ms"*: median = mot khung 60 fps;
    p95 vuot 16,7 ms do luong tu nhip man hinh, khong phai giat nhin thay; khung > 25 ms moi la giat that.
    Can cu CI Linux run `47436595759`: `patterns-datatable--rows-1000` p95 17,20 · median 16,70 · max 22,70;
    `templates-crud-danhsach--rows-1000` p95 18,70 · median 16,60 · max 21,20.

    NGU NGHIA EXIT:
      * 0 = dat (moi story median <= 16,7 ms VA max <= 25 ms)
      * 1 = co story vuot median/max, hoac file bao cao thieu/cu/hong, hoac < 2 story
      * 2 = thieu `packages/ui/storybook-static` hoac Playwright/Chromium (loi moi truong), hoac
            `-ChiDocBaoCao` thieu `-TepBaoCao`/khong thay tep chi dinh

    WINDOWS: `BO QUA` + exit 0 (`D-414`: do tren CI Linux; `D-335`).

    CHE DO KIEM THU TAT DINH (`-ChiDocBaoCao -TepBaoCao <tep>`): bo qua kiem moi truong, khong chay
    Playwright, khong kiem mtime; doc dung tep JSON duoc chi dinh roi danh gia y het (exit 0/1). Dung cho
    `tools/test-cong-kiem.ps1`; chay duoc ca tren Windows lan Linux.

    🔒 KHONG noi nguong median/max: 16,7 ms / 25 ms la hop dong cua `D-414`.
#>
[CmdletBinding()]
param(
    [string]$GocRepo = '',
    [double]$NguongMedianMs = 16.7,
    [double]$NguongMaxMs = 25,
    [int]$SoStoryToiThieu = 2,
    [string]$TepBaoCao = '',
    [switch]$ChiDocBaoCao
)

$ErrorActionPreference = 'Stop'

. (Join-Path $PSScriptRoot 'nen-tang.ps1')

<#
    🔒 **HAM THUAN danh gia bao cao** — dung chung cho duong chay that va che do `-ChiDocBaoCao` (de
    logic chi co MOT ban, khong bi lech giua hai duong). Tra `{ Ma; Dong }`; khong ghi thang ra pipeline
    (tranh dong chu bi coi la gia tri tra ve — bai hoc "ong danh lam mat exit code").
#>
function DanhGia-BaoCaoPerf {
    param(
        $Bao,
        [double]$NguongMedianMs,
        [double]$NguongMaxMs,
        [int]$SoStoryToiThieu,
        [int]$MaPlaywright = 0
    )

    $dong = [System.Collections.Generic.List[string]]::new()
    $stories = @($Bao.stories)

    $dong.Add('')
    $dong.Add(("  perf story ({0} story · median <= {1} ms VA max <= {2} ms · p95 chi de theo doi · tatCaDat={3})" -f $stories.Count, $NguongMedianMs, $NguongMaxMs, $Bao.tatCaDat))
    $dong.Add('  ------------------------------')

    $vuot = $false

    foreach ($s in $stories) {
        # ⚠️ Fail-closed: thieu `median`/`max` thi coi la VUOT (`[double]$null` = 0 se lot luoi).
        $median = if ($null -ne $s.median) { [double]$s.median } else { [double]::NaN }
        $max = if ($null -ne $s.max) { [double]$s.max } else { [double]::NaN }
        $p95 = if ($null -ne $s.p95) { [double]$s.p95 } else { [double]::NaN }
        $frames = if ($null -ne $s.frames) { $s.frames } else { 0 }

        $dat = (-not ([double]::IsNaN($median))) -and (-not ([double]::IsNaN($max))) -and
        ($median -le $NguongMedianMs) -and ($max -le $NguongMaxMs)

        if (-not $dat) { $vuot = $true }

        $nhan = if ($dat) { 'dat' } else { 'VUOT' }
        $dong.Add(("  {0,-40} median={1,6:N2} max={2,6:N2} p95={3,6:N2} frames={4,4} [{5}]" -f $s.id, $median, $max, $p95, $frames, $nhan))
    }

    if ($stories.Count -lt $SoStoryToiThieu) {
        $dong.Add(("HIEU NANG DATATABLE DO (exit 1): chi co {0} story, can >= {1}." -f $stories.Count, $SoStoryToiThieu))
        return [pscustomobject]@{ Ma = 1; Dong = @($dong) }
    }

    if ($Bao.tatCaDat -ne $true -or $vuot -or $MaPlaywright -ne 0) {
        $dong.Add('')
        $dong.Add(("HIEU NANG DATATABLE DO (exit 1): co story median > {0} ms hoac max > {1} ms (KHONG noi nguong — D-414)." -f $NguongMedianMs, $NguongMaxMs))
        return [pscustomobject]@{ Ma = 1; Dong = @($dong) }
    }

    $dong.Add('')
    $dong.Add(("HIEU NANG DATATABLE DAT: {0}/{0} story median <= {1} ms VA max <= {2} ms (D-414)." -f $stories.Count, $NguongMedianMs, $NguongMaxMs))
    return [pscustomobject]@{ Ma = 0; Dong = @($dong) }
}

$tepChiDinh = if ($TepBaoCao -ne '') { $TepBaoCao } else { '' }

# ── CHE DO TAT DINH: doc dung tep duoc chi dinh, danh gia y het (chay duoc tren Windows) ───────────
# 🔑 Phai dat TRUOC nhanh `BO QUA` Windows va TRUOC moi kiem moi truong.
if ($ChiDocBaoCao) {
    if ([string]::IsNullOrWhiteSpace($tepChiDinh)) {
        Write-Output 'KHONG DOC DUOC BAO CAO (exit 2): -ChiDocBaoCao can -TepBaoCao <duong dan>.'
        exit 2
    }

    if (-not (Test-Path $tepChiDinh)) {
        Write-Output ("KHONG DOC DUOC BAO CAO (exit 2): khong thay tep {0}." -f $tepChiDinh)
        exit 2
    }

    try {
        $bao = Get-Content $tepChiDinh -Raw | ConvertFrom-Json
    }
    catch {
        Write-Output ("HIEU NANG DATATABLE DO (exit 1): khong parse duoc bao cao: {0}" -f $_.Exception.Message)
        exit 1
    }

    $kq = DanhGia-BaoCaoPerf -Bao $bao -NguongMedianMs $NguongMedianMs -NguongMaxMs $NguongMaxMs -SoStoryToiThieu $SoStoryToiThieu
    $kq.Dong | ForEach-Object { Write-Output $_ }
    exit $kq.Ma
}

$goc = if ($GocRepo -ne '') { $GocRepo } else { $script:GocRepo }
$admin = Join-Path $goc 'apps/admin-web'
$storybook = Join-Path $goc 'packages/ui/storybook-static'
$tepBaoCao = if ($tepChiDinh -ne '') { $tepChiDinh } else { Join-Path $admin 'e2e/visual/.run/perf-story-patterns-summary.json' }

if ($script:LaWindows) {
    Write-Output '⚠️ BỎ QUA (Windows — đo trên CI Linux, D-414/D-335)'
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

$kq = DanhGia-BaoCaoPerf -Bao $bao -NguongMedianMs $NguongMedianMs -NguongMaxMs $NguongMaxMs -SoStoryToiThieu $SoStoryToiThieu -MaPlaywright $ma
$kq.Dong | ForEach-Object { Write-Output $_ }
Remove-Item $tepLog -Force -ErrorAction SilentlyContinue
exit $kq.Ma
