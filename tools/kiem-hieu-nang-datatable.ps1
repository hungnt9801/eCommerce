<#
.SYNOPSIS
    Cong HIEU NANG DataTable 60 fps tren CI Linux (`BR-08`, `D-414`, `D-415`, WP-52/U52-b5).

.DESCRIPTION
    Chay Playwright Chromium headless voi harness story (`e2e/visual/playwright.story.config.ts`),
    loc dung ca perf (`perf.*60fps`), roi doc bao cao `.run/perf-story-patterns-summary.json`:

      * file PHAI MOI hon luc bat dau (khong doc bao cao cu);
      * `tatCaDat === true` va >= 2 story;
      * bao cao la mang PHANG `stories[]` = 2 story x 3 luot (moi luot co `id`, `lan`, `median`, `max`, `p95`, `frames`);
      * moi story PHAI co DUNG 3 luot (thieu/thua ⇒ exit 1, fail-closed);
      * luot dat khi `median <= 16,7 ms` VA `max <= 25 ms`; story dat khi co >= 2/3 luot dat; p95 van in ra nhung KHONG quyet dinh.

    `D-414` (nguoi chot, 05/12/2026) thay tieu chi cu *"p95 <= 16,7 ms"*: median = mot khung 60 fps;
    p95 vuot 16,7 ms do luong tu nhip man hinh, khong phai giat nhin thay; khung > 25 ms moi la giat that.
    Can cu CI Linux run `47436595759`: `patterns-datatable--rows-1000` p95 17,20 · median 16,70 · max 22,70;
    `templates-crud-danhsach--rows-1000` p95 18,70 · median 16,60 · max 21,20.

    `D-415` (nguoi chot, 05/12/2026): MOI story chay **3 LUOT DOC LAP**; story DAT khi **>= 2/3 luot dat**.
    Ly do: mot lan do don le bi spike scheduler/GC (Docker Desktop tung do max 219,20 ms) ⇒ 3 luot doc lap
    + quy tac >= 2/3 van bat duoc giat that (2/3 luot vuot la DO) ma khong nguong nao bi noi.

    NGU NGHIA EXIT:
      * 0 = dat (moi story du 3 luot, >= 2/3 luot median <= 16,7 ms VA max <= 25 ms, >= 2 story, tatCaDat = true)
      * 1 = co story khong dat, story khong du dung 3 luot, file bao cao thieu/cu/hong, hoac < 2 story
      * 2 = thieu `packages/ui/storybook-static` hoac Playwright/Chromium (loi moi truong), hoac
            `-ChiDocBaoCao` thieu `-TepBaoCao`/khong thay tep chi dinh

    WINDOWS: `BO QUA` + exit 0 (`D-414`: do tren CI Linux; `D-335`).

    CHE DO KIEM THU TAT DINH (`-ChiDocBaoCao -TepBaoCao <tep>`): bo qua kiem moi truong, khong chay
    Playwright, khong kiem mtime; doc dung tep JSON duoc chi dinh roi danh gia y het (exit 0/1). Dung cho
    `tools/test-cong-kiem.ps1`; chay duoc ca tren Windows lan Linux.

    🔒 KHONG noi nguong median/max: 16,7 ms / 25 ms la hop dong cua `D-414`/`D-415`.

    TINH TRANG MAY (`D-648`, chi tren duong chay that, CHI THONG TIN - khong doi ma thoat theo chieu nao):
      * truoc khi do: dung dung tien trinh `VBCSCompiler` (build server do `dotnet build` cua cac buoc truoc
        trong cong de lai; `/nodeReuse:false` khong tat no) va in PID + giay CPU + RSS cua no;
      * ngay truoc va ngay sau luot Playwright: so nhan, ten CPU, tai may, so container, 10 tien trinh CPU cao nhat.
      Moi lan chup CHI 2 dong: `kiem-tat-ca.ps1` chi in 20 dong cuoi cua log script nay vao `gate.log`
      (1 dong don + 2 + 2 + 15 dong bang = 20). Them dong o day se day dong dau ra khoi `gate.log`
      (ban day du van nam trong `fe-perf-datatable.log`). Khong lay mau nen, khong cho.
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

    # D-415 (nguoi chot, 05/12/2026): MOI story chay DUNG 3 luot doc lap; story DAT khi >= 2/3 luot dat.
    $soLanMoiStory = 3
    $soLanDatToiThieu = 2

    $dong = [System.Collections.Generic.List[string]]::new()
    $stories = @($Bao.stories)

    # Nhom cac luot theo `id`, GIU THU TU XUAT HIEN (bao cao la mang phang 2 story x 3 luot).
    $nhom = [ordered]@{}
    foreach ($s in $stories) {
        $id = [string]$s.id
        if (-not $nhom.Contains($id)) {
            $nhom[$id] = [System.Collections.Generic.List[object]]::new()
        }
        $nhom[$id].Add($s)
    }

    $dong.Add('')
    $dong.Add(("  perf story ({0} story · {1} luot/story · moi luot median <= {2} ms VA max <= {3} ms · story DAT khi >= {4}/{1} luot dat · p95 chi de theo doi · tatCaDat={5})" -f $nhom.Count, $soLanMoiStory, $NguongMedianMs, $NguongMaxMs, $soLanDatToiThieu, $Bao.tatCaDat))
    $dong.Add('  ------------------------------')

    $saiSoLuot = $false
    $coStoryVuot = $false

    foreach ($id in $nhom.Keys) {
        $ds = @($nhom[$id])
        $dong.Add(("  {0}" -f $id))

        $soDat = 0
        $i = 0
        foreach ($s in $ds) {
            $i++
            # 📌 `lan` do harness ghi (1..3); thieu thi dung thu tu xuat hien.
            $lan = if ($null -ne $s.lan) { $s.lan } else { $i }

            # ⚠️ Fail-closed: thieu `median`/`max` thi coi la VUOT (`[double]$null` = 0 se lot luoi).
            $median = if ($null -ne $s.median) { [double]$s.median } else { [double]::NaN }
            $max = if ($null -ne $s.max) { [double]$s.max } else { [double]::NaN }
            $p95 = if ($null -ne $s.p95) { [double]$s.p95 } else { [double]::NaN }
            $frames = if ($null -ne $s.frames) { $s.frames } else { 0 }

            $datLuot = (-not ([double]::IsNaN($median))) -and (-not ([double]::IsNaN($max))) -and
            ($median -le $NguongMedianMs) -and ($max -le $NguongMaxMs)

            if ($datLuot) { $soDat++ }

            $nhanLuot = if ($datLuot) { 'dat' } else { 'VUOT' }
            $dong.Add(("     luot {0}/{1}  median={2,6:N2} max={3,6:N2} p95={4,6:N2} frames={5,4} [{6}]" -f $lan, $soLanMoiStory, $median, $max, $p95, $frames, $nhanLuot))
        }

        # 🔒 Story dat khi DU 3 luot VA >= 2 luot dat (thieu luot ⇒ khong dat — fail-closed, D-415).
        $datStory = ($ds.Count -eq $soLanMoiStory) -and ($soDat -ge $soLanDatToiThieu)
        $nhanStory = if ($datStory) { 'DAT' } else { 'VUOT' }
        $dong.Add(("     => {0}/{1} luot dat [{2}]" -f $soDat, $soLanMoiStory, $nhanStory))

        if ($ds.Count -ne $soLanMoiStory) {
            $saiSoLuot = $true
            $dong.Add(("     ⚠️ story {0} co {1} luot, CAN DUNG {2} luot doc lap (D-415)" -f $id, $ds.Count, $soLanMoiStory))
        }

        if (-not $datStory) { $coStoryVuot = $true }
    }

    if ($saiSoLuot) {
        $dong.Add('')
        $dong.Add(("HIEU NANG DATATABLE DO (exit 1): moi story can dung {0} luot doc lap — thieu/thua luot la KHONG DAT (D-415)." -f $soLanMoiStory))
        return [pscustomobject]@{ Ma = 1; Dong = @($dong) }
    }

    if ($nhom.Count -lt $SoStoryToiThieu) {
        $dong.Add(("HIEU NANG DATATABLE DO (exit 1): chi co {0} story, can >= {1}." -f $nhom.Count, $SoStoryToiThieu))
        return [pscustomobject]@{ Ma = 1; Dong = @($dong) }
    }

    if ($coStoryVuot -or $Bao.tatCaDat -ne $true -or $MaPlaywright -ne 0) {
        $dong.Add('')
        $dong.Add(("HIEU NANG DATATABLE DO (exit 1): co story khong dat >= {0}/{1} luot (moi luot median <= {2} ms VA max <= {3} ms; KHONG noi nguong — D-414/D-415)." -f $soLanDatToiThieu, $soLanMoiStory, $NguongMedianMs, $NguongMaxMs))
        return [pscustomobject]@{ Ma = 1; Dong = @($dong) }
    }

    $dong.Add('')
    $dong.Add(("HIEU NANG DATATABLE DAT: {0}/{0} story, moi story >= {1}/{2} luot dat (median <= {3} ms VA max <= {4} ms — D-414/D-415)." -f $nhom.Count, $soLanDatToiThieu, $soLanMoiStory, $NguongMedianMs, $NguongMaxMs))
    return [pscustomobject]@{ Ma = 0; Dong = @($dong) }
}

# ── D-648: TINH TRANG MAY (chi thong tin) ───────────────────────────────────────────────────────────
# Moi loi doc deu thanh chu "CANH BAO" trong dong, KHONG nem ra ngoai: khong duoc doi ma thoat cua cong.
function Doc-ThongTinMay {
    param([scriptblock]$Doc)

    try {
        $giaTri = [string](& $Doc)
        if ([string]::IsNullOrWhiteSpace($giaTri)) { throw 'khong co du lieu' }
        return $giaTri.Trim()
    }
    catch {
        return ('CANH BAO khong doc duoc ({0})' -f ($_.Exception.Message -replace '\s+', ' '))
    }
}

# Ten ngan cua tien trinh tu dong lenh: "dotnet:testhost.dll", "node:cli.js", "chrome-headless-shell:renderer".
function Lay-TenNgan {
    param([string]$DongLenh)

    $phan = @($DongLenh -split '\s+')
    $ten = ($phan[0] -split '/')[-1]
    $tepChay = $phan | Select-Object -Skip 1 | Where-Object { $_ -match '\.(dll|js|mjs|cjs|ps1)$' } | Select-Object -First 1
    if ($tepChay) { return ('{0}:{1}' -f $ten, ($tepChay -split '/')[-1]) }
    if ($DongLenh -match '\s--type=([\w-]+)') { return ('{0}:{1}' -f $ten, $Matches[1]) }
    return $ten
}

function Lay-DongTinhTrangMay {
    param([string]$Moc)

    $tenCpu = Doc-ThongTinMay {
        (Get-Content '/proc/cpuinfo' | Where-Object { $_ -match '^model name' } | Select-Object -First 1) -replace '^model name\s*:\s*', ''
    }
    $tai = Doc-ThongTinMay { ((Get-Content '/proc/loadavg' -Raw) -split '\s+')[0..2] -join ' ' }
    $container = Doc-ThongTinMay {
        $ds = @(& docker ps --format '{{.Names}}' 2>$null)
        if ($LASTEXITCODE -ne 0) { throw "docker ps exit $LASTEXITCODE" }
        '{0} ({1})' -f $ds.Count, ($ds -join ',')
    }
    $top = Doc-ThongTinMay {
        $dong = @(& ps -eo 'pid=,pcpu=,cputimes=,args=' --sort=-pcpu 2>$null)
        if ($LASTEXITCODE -ne 0) { throw "ps exit $LASTEXITCODE" }
        $ds = foreach ($d in $dong) {
            if ([string]$d -notmatch '^\s*(\d+)\s+([\d.]+)\s+(\d+)\s+(.+)$') { continue }
            $maTienTrinh = $Matches[1]; $phanTram = $Matches[2]; $giay = $Matches[3]
            $ten = Lay-TenNgan $Matches[4]
            if ($ten -eq 'ps') { continue } # chinh lenh do nay
            '{0}#{1} {2}%/{3}s' -f $ten, $maTienTrinh, $phanTram, $giay
        }
        @($ds | Select-Object -First 10) -join ' | '
    }

    "  may {0} (D-648, chi thong tin): nhan={1} | cpu={2} | tai 1/5/15 phut={3} | container dang chay={4}" -f $Moc, [Environment]::ProcessorCount, $tenCpu, $tai, $container
    "  may {0} top10 CPU (ten#pid pcpu/giay CPU; pcpu cua ps = trung binh tu luc tien trinh chay): {1}" -f $Moc, $top
}

# `dotnet build` cua cac buoc truoc trong cong de lai build server `VBCSCompiler` (song toi 10 phut) =>
# dung DUNG tien trinh do truoc khi do (D-648 (3b)). Khong cho, khong dung tien trinh nao khac.
function Dung-BuildServerSotLai {
    try {
        $dong = @(& ps -eo 'pid=,cputimes=,rss=,args=' 2>$null)
        if ($LASTEXITCODE -ne 0) { throw "ps exit $LASTEXITCODE" }
        $ketQua = foreach ($d in $dong) {
            if ([string]$d -notmatch '^\s*(\d+)\s+(\d+)\s+(\d+)\s+(.+)$') { continue }
            $maTienTrinh = [int]$Matches[1]; $giay = $Matches[2]; $rssMb = [int]([long]$Matches[3] / 1024)
            if ($Matches[4] -notmatch '(^|/)VBCSCompiler(\.dll)?"?\s+"?-pipename:') { continue }
            try {
                Stop-Process -Id $maTienTrinh -Force
                'da dung VBCSCompiler pid={0} (CPU {1}s, RSS {2} MB)' -f $maTienTrinh, $giay, $rssMb
            }
            catch {
                'CANH BAO khong dung duoc VBCSCompiler pid={0} ({1})' -f $maTienTrinh, ($_.Exception.Message -replace '\s+', ' ')
            }
        }
        $moTa = if (@($ketQua).Count -gt 0) { @($ketQua) -join '; ' } else { 'khong co VBCSCompiler dang chay' }
    }
    catch {
        $moTa = 'CANH BAO khong doc duoc danh sach tien trinh ({0})' -f ($_.Exception.Message -replace '\s+', ' ')
    }

    "  don build server truoc khi do (D-648): {0}" -f $moTa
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

Dung-BuildServerSotLai | ForEach-Object { Write-Output $_ }
Lay-DongTinhTrangMay -Moc 'TRUOC' | ForEach-Object { Write-Output $_ }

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

# Sau khi `$ma` da giu ma thoat cua Playwright: lenh phu o day khong con anh huong ket qua.
Lay-DongTinhTrangMay -Moc 'SAU' | ForEach-Object { Write-Output $_ }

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
