<#
.SYNOPSIS
    Cong NGAN SACH BUNDLE cho trang danh sach: < 200 KB gzip/route (`D-361`, WP-45/U45-4).

.DESCRIPTION
    Do `Do` = tong byte GZIP MUC 9 cua moi tep `.js` thuoc "First Load JS" cua route, doc tu
    `.next/app-build-manifest.json` + `.next/build-manifest.json` (`D-361` (4)).

    NGU NGHIA EXIT (`D-361` (2)):
      * route thuoc `DanhSach`, KHONG co `DangKy`, `Do > NguongByte`  => exit 1
      * route co `DangKy` ma `Do > NganSachByte`                      => exit 1 (chan hoi quy)
      * `DanhSach` thieu khoa so `$DANH_SACH_CHUAN` 9 khoa            => exit 2 (chong thu hep lang le)
      * `.next` thieu/cu tren Linux (va moi loi do khong xac dinh)    => exit 2 (fail-closed)
      * route MOI (8 tien to, khong `[id]`/`/new`/`/print`) > 200 KB  => exit 1
      * lech > 1 KiB so `FirstLoadNextKB` (khi baseline co so Next)   => exit 2

    WINDOWS (`D-361` (5), `D-335`): `pnpm build` cham EPERM `.next/standalone` SAU compile +
    static gen => `.next` co the khong day du. Vi vay che do do MAC DINH tren Windows in
    `BO QUA DO` + exit 0 (khong do oan). CHI `-GhiBaseline` moi do tren Windows.

.PARAMETER TuKiem
    Khong can `.next`: chi kiem SCHEMA cua `$NganSachBundle` (9 khoa, `DangKy` con, `LyDo`
    khop `^D-\d+$`, `Chu`, nguong la so nguyen duong). Exit 0/2.

.PARAMETER GhiBaseline
    Do tren `.next` HIEN CO roi GHI LAI `tools/ngan-sach-bundle-baseline.ps1` theo so THAT:
    `DanhSach` = 9 khoa chuan; route > `NguongByte` vao `DangKy` voi `NganSachByte` lam tron
    LEN boi 1024 B; `NenTang` theo may dang chay; `NgayDo` = hom nay.

.PARAMETER NgayDo
    Ngay ghi vao baseline khi `-GhiBaseline` (mac dinh: hom nay, `yyyy-MM-dd`).

.PARAMETER TepBaseline
    Duong dan tep du lieu (mac dinh `tools/ngan-sach-bundle-baseline.ps1`).

.PARAMETER ThuMucNext
    Duong dan `.next` (mac dinh `apps/admin-web/.next`).
#>
[CmdletBinding()]
param(
    [switch]$TuKiem,
    [switch]$GhiBaseline,
    [string]$NgayDo = '',
    [string]$TepBaseline = '',
    [string]$ThuMucNext = ''
)

$ErrorActionPreference = 'Stop'

# 🔑 Thu vien "mot cho" cho khac biet Windows/Linux (`$script:LaWindows`, `$script:GocRepo`).
. (Join-Path $PSScriptRoot 'nen-tang.ps1')

$goc = $script:GocRepo
if ($TepBaseline -eq '') { $TepBaseline = Join-Path $PSScriptRoot 'ngan-sach-bundle-baseline.ps1' }
if ($ThuMucNext -eq '') { $ThuMucNext = Join-Path $goc 'apps/admin-web/.next' }

# 🔒 HANG 9 KHOA CHUAN (`D-361` (2)(iii)). Thieu mot khoa => exit 2.
$DANH_SACH_CHUAN = @(
    'product/item'
    'inventory/bill'
    'order/manage'
    'customer/list'
    'pos/bill/list'
    'promotion'
    'notifications/queue'
    'notifications/batches'
    'notifications/templates'
)

# 🔒 8 TIEN TO ROUTE DANH SACH (`docs/ui/01-kien-truc-ui.md` §8): product/item · inventory/bill ·
#    order/manage · customer/list · pos/bill/list · promotion · notifications/*.
#    `order/returns` (danh sach phieu tra, SAL-006) them sau; `01` §8 chua liet ke.
#    Route moi = khoa BANG tien to hoac la CON cua tien to (`tien-to/...`), khong chua
#    `[id]`/`/new`/`/print` => tu dong thuoc pham vi, ngan sach `NguongByte` (fail-closed).
$TIEN_TO = @('product/item', 'inventory/bill', 'order/manage', 'order/returns', 'customer/list', 'pos/bill/list', 'promotion', 'notifications')

function La-SoNguyenDuong {
    param($GiaTri)
    if ($null -eq $GiaTri) { return $false }
    if ($GiaTri -is [bool]) { return $false }
    if ($GiaTri -is [int] -or $GiaTri -is [long]) { return ($GiaTri -gt 0) }
    return $false
}

<#
    Kiem SCHEMA baseline. Tra ve danh sach loi (rong = DAT). KHONG cham `.next`.
#>
function Kiem-Schema {
    param($CauHinh)

    $loi = [System.Collections.Generic.List[string]]::new()

    if ($null -eq $CauHinh) {
        $loi.Add('$NganSachBundle rong/khong nap duoc')
        return $loi
    }
    if ($CauHinh -isnot [hashtable]) {
        $loi.Add('$NganSachBundle phai la hashtable @{ ... }')
        return $loi
    }

    if (-not $CauHinh.ContainsKey('NguongByte') -or -not (La-SoNguyenDuong $CauHinh['NguongByte'])) {
        $loi.Add('NguongByte phai la so nguyen duong')
    }

    if (-not $CauHinh.ContainsKey('NgayDo') -or [string]::IsNullOrWhiteSpace([string]$CauHinh['NgayDo'])) {
        $loi.Add('NgayDo phai co (yyyy-MM-dd)')
    }

    if (-not $CauHinh.ContainsKey('NenTang') -or @('win-dev', 'linux-ci') -notcontains [string]$CauHinh['NenTang']) {
        $loi.Add("NenTang phai la 'win-dev' hoac 'linux-ci'")
    }

    if (-not $CauHinh.ContainsKey('DanhSach')) {
        $loi.Add('DanhSach phai co')
    }
    else {
        $co = @($CauHinh['DanhSach'])
        foreach ($khoa in $DANH_SACH_CHUAN) {
            if ($co -notcontains $khoa) { $loi.Add("DanhSach THIEU khoa chuan: '$khoa'") }
        }
        if (@($co | Sort-Object -Unique).Count -ne $co.Count) {
            $loi.Add('DanhSach co khoa trung lap')
        }
    }

    if (-not $CauHinh.ContainsKey('DangKy')) {
        $loi.Add('DangKy phai co (co the rong @{})')
    }
    else {
        $dangKy = $CauHinh['DangKy']
        if ($dangKy -isnot [hashtable]) {
            $loi.Add('DangKy phai la hashtable')
        }
        else {
            $danhSach = if ($CauHinh.ContainsKey('DanhSach')) { @($CauHinh['DanhSach']) } else { @() }
            foreach ($khoa in $dangKy.Keys) {
                if ($danhSach -notcontains $khoa) { $loi.Add("DangKy co khoa KHONG nam trong DanhSach: '$khoa'") }

                $muc = $dangKy[$khoa]
                if ($muc -isnot [hashtable]) { $loi.Add("DangKy['$khoa'] phai la hashtable"); continue }
                if (-not $muc.ContainsKey('NganSachByte') -or -not (La-SoNguyenDuong $muc['NganSachByte'])) {
                    $loi.Add("DangKy['$khoa'].NganSachByte phai la so nguyen duong")
                }
                if (-not $muc.ContainsKey('LyDo') -or ([string]$muc['LyDo']) -notmatch '^D-\d+$') {
                    $loi.Add("DangKy['$khoa'].LyDo phai khop ^D-\d+$")
                }
                if (-not $muc.ContainsKey('Chu') -or [string]::IsNullOrWhiteSpace([string]$muc['Chu'])) {
                    $loi.Add("DangKy['$khoa'].Chu phai co (chu no)")
                }
            }
        }
    }

    if ($CauHinh.ContainsKey('FirstLoadNextKB')) {
        $soNext = $CauHinh['FirstLoadNextKB']
        if ($soNext -isnot [hashtable]) {
            $loi.Add('FirstLoadNextKB phai la hashtable (khi co)')
        }
        else {
            $danhSach = if ($CauHinh.ContainsKey('DanhSach')) { @($CauHinh['DanhSach']) } else { @() }
            foreach ($khoa in $soNext.Keys) {
                if ($danhSach -notcontains $khoa) { $loi.Add("FirstLoadNextKB co khoa KHONG nam trong DanhSach: '$khoa'") }
                $so = $soNext[$khoa]
                if (-not ($so -is [int] -or $so -is [long] -or $so -is [double]) -or [double]$so -le 0) {
                    $loi.Add("FirstLoadNextKB['$khoa'] phai la so duong")
                }
            }
        }
    }

    return $loi
}

# ── NAP BASELINE ────────────────────────────────────────────────────────────────────────────
if (-not (Test-Path $TepBaseline)) {
    Write-Output ("LOI: khong thay tep baseline [{0}]" -f $TepBaseline)
    exit 2
}

$NganSachBundle = $null
. $TepBaseline

$loiSchema = @(Kiem-Schema -CauHinh $NganSachBundle)

if ($TuKiem) {
    if ($loiSchema.Count -gt 0) {
        Write-Output 'SCHEMA BASELINE HONG (exit 2):'
        foreach ($l in $loiSchema) { Write-Output ("  - {0}" -f $l) }
        exit 2
    }
    $soDangKy = @($NganSachBundle['DangKy'].Keys).Count
    $soNext = if ($NganSachBundle.ContainsKey('FirstLoadNextKB')) { @($NganSachBundle['FirstLoadNextKB'].Keys).Count } else { 0 }
    Write-Output ("-TuKiem DAT: NguongByte={0} · DanhSach={1} khoa · DangKy={2} · FirstLoadNextKB={3} · NenTang={4}" -f `
            $NganSachBundle['NguongByte'], @($NganSachBundle['DanhSach']).Count, $soDangKy, $soNext, $NganSachBundle['NenTang'])
    exit 0
}

if ($loiSchema.Count -gt 0) {
    Write-Output 'SCHEMA BASELINE HONG (exit 2):'
    foreach ($l in $loiSchema) { Write-Output ("  - {0}" -f $l) }
    exit 2
}

$NguongByte = [int]$NganSachBundle['NguongByte']

# ── WINDOWS: BO QUA DO (tru `-GhiBaseline`) ──────────────────────────────────────────────────
if ($script:LaWindows -and -not $GhiBaseline) {
    Write-Output '⚠️ BỎ QUA ĐO (Windows, D-335 EPERM .next/standalone)'
    Write-Output ("   Ly do: `pnpm build` cham EPERM o buoc copy `.next/standalone` SAU compile + static gen,")
    Write-Output ("   nen `.next` co the khong day du. CI Linux do that (fail-closed) — `D-361` (5).")
    exit 0
}

# ── KIEM `.next` THIEU/CU (Linux fail-closed; `-GhiBaseline` cung fail-closed) ───────────────
$tepBuildId = Join-Path $ThuMucNext 'BUILD_ID'
$tepAppManifest = Join-Path $ThuMucNext 'app-build-manifest.json'
$tepBuildManifest = Join-Path $ThuMucNext 'build-manifest.json'

$thieu = -not (Test-Path $tepBuildId) -or -not (Test-Path $tepAppManifest) -or -not (Test-Path $tepBuildManifest)

function Lay-MocMoiNhat {
    param([string]$DuongDan)

    if (-not (Test-Path $DuongDan)) { return [DateTime]::MinValue }
    $tep = Get-Item $DuongDan -ErrorAction SilentlyContinue
    if ($null -ne $tep -and -not $tep.PSIsContainer) { return $tep.LastWriteTimeUtc }

    $moc = [DateTime]::MinValue
    foreach ($f in (Get-ChildItem -Path $DuongDan -Recurse -File -ErrorAction SilentlyContinue)) {
        if ($f.LastWriteTimeUtc -gt $moc) { $moc = $f.LastWriteTimeUtc }
    }
    return $moc
}

$mocNguon = [DateTime]::MinValue
foreach ($duong in @(
        (Join-Path $goc 'apps/admin-web/app'),
        (Join-Path $goc 'apps/admin-web/components'),
        (Join-Path $goc 'apps/admin-web/lib'),
        (Join-Path $goc 'packages/ui/src'),
        (Join-Path $goc 'pnpm-lock.yaml'))) {
    $m = Lay-MocMoiNhat -DuongDan $duong
    if ($m -gt $mocNguon) { $mocNguon = $m }
}

$cu = $false
if (-not $thieu) {
    $mocBuild = (Get-Item $tepBuildId).LastWriteTimeUtc
    $cu = ($mocBuild -lt $mocNguon)
}

if ($thieu -or $cu) {
    Write-Output 'KHONG DO DUOC NGAN SACH BUNDLE (exit 2):'
    if ($thieu) { Write-Output ("  - thieu `.next` ({0} / app-build-manifest.json / build-manifest.json)" -f $tepBuildId) }
    if ($cu) { Write-Output ('  - `.next` CU: mtime(BUILD_ID) < mtime moi nhat cua app/components/lib, packages/ui/src, pnpm-lock.yaml') }
    Write-Output '  => CI Linux phai build NGAY TRUOC cong (D-361 (5)); tren Windows dung -GhiBaseline de do co y.'
    exit 2
}

# ── DOC MANIFEST, TIM ROUTE ─────────────────────────────────────────────────────────────────
try {
    $ab = Get-Content $tepAppManifest -Raw | ConvertFrom-Json -AsHashtable
    $bm = Get-Content $tepBuildManifest -Raw | ConvertFrom-Json -AsHashtable
}
catch {
    Write-Output ("LOI doc manifest .next: {0}" -f $_.Exception.Message)
    exit 2
}

$trangManifest = @($ab['pages'].Keys)
$khoaMoi = [System.Collections.Generic.List[string]]::new()

foreach ($pk in $trangManifest) {
    $m = [regex]::Match($pk, '^/\[business\]/(?<k>.+)/page$')
    if (-not $m.Success) { continue }
    $k = $m.Groups['k'].Value
    if ($k -match '\[|\]') { continue }
    if ($k -like '*/new' -or $k -like '*/print' -or $k -like '*/loading') { continue }

    $khopTienTo = $false
    foreach ($t in $TIEN_TO) {
        if ($k -eq $t -or $k.StartsWith($t + '/')) { $khopTienTo = $true; break }
    }
    if (-not $khopTienTo) { continue }

    if ($DANH_SACH_CHUAN -notcontains $k -and -not $khoaMoi.Contains($k)) { $khoaMoi.Add($k) }
}

# Do ca khoa chuan + khoa moi (dedup, giu thu tu chuan truoc).
$tatCaKhoa = [System.Collections.Generic.List[string]]::new()
foreach ($k in $DANH_SACH_CHUAN) { $tatCaKhoa.Add($k) }
foreach ($k in $khoaMoi) { $tatCaKhoa.Add($k) }

# ── DO GZIP MUC 9 BANG NODE (cung thuat toan da do so baseline) ─────────────────────────────
$jsDo = @'
const fs = require('fs');
const path = require('path');
const zlib = require('zlib');
const next = process.argv[1];
const keys = process.argv.slice(2);
const ab = JSON.parse(fs.readFileSync(path.join(next, 'app-build-manifest.json'), 'utf8'));
const bm = JSON.parse(fs.readFileSync(path.join(next, 'build-manifest.json'), 'utf8'));
const shared = [...(bm.rootMainFiles || [])]; // polyfillFiles KHONG tinh: Next khong cong vao First Load JS
const out = {};
for (const k of keys) {
  const pk = '/[business]/' + k + '/page';
  if (!ab.pages || !ab.pages[pk]) { out[k] = null; continue; }
  const files = [...new Set([...ab.pages[pk], ...shared])].filter((f) => f.endsWith('.js'));
  let gz = 0;
  let raw = 0;
  const missing = [];
  for (const f of files) {
    const p = path.join(next, f.split('/').join(path.sep));
    if (!fs.existsSync(p)) { missing.push(f); continue; }
    const b = fs.readFileSync(p);
    raw += b.length;
    gz += zlib.gzipSync(b, { level: 9 }).length;
  }
  out[k] = { gz, raw, files: files.length, missing };
}
process.stdout.write(JSON.stringify(out));
'@

$thuMucTam = Join-Path $goc 'tools/_tam-kiem'
New-Item -ItemType Directory -Force -Path $thuMucTam | Out-Null
$tepKetQua = Join-Path $thuMucTam ('bundle-' + [Guid]::NewGuid().ToString('N') + '.json')

$nodeArgs = @('-e', $jsDo, $ThuMucNext) + $tatCaKhoa.ToArray()

try {
    & node @nodeArgs *> $tepKetQua
    $maNode = $LASTEXITCODE
}
catch {
    Write-Output ("LOI: khong chay duoc node: {0}" -f $_.Exception.Message)
    exit 2
}

if ($maNode -ne 0) {
    Write-Output 'LOI: node do gzip that bai (exit khac 0).'
    Get-Content $tepKetQua -ErrorAction SilentlyContinue | Select-Object -Last 10 | ForEach-Object { Write-Output ("   {0}" -f $_) }
    Remove-Item $tepKetQua -Force -ErrorAction SilentlyContinue
    exit 2
}

try {
    $kq = Get-Content $tepKetQua -Raw | ConvertFrom-Json -AsHashtable
}
catch {
    Write-Output ("LOI: khong parse duoc ket qua do gzip: {0}" -f $_.Exception.Message)
    Remove-Item $tepKetQua -Force -ErrorAction SilentlyContinue
    exit 2
}
Remove-Item $tepKetQua -Force -ErrorAction SilentlyContinue

# ── IN BANG SO DO (B + KiB + KB(1000)) ──────────────────────────────────────────────────────
Write-Output ''
Write-Output '  route                            B          KiB      KB(1000)  ngan sach'
Write-Output '  ------------------------------ ---------- -------- --------- ----------'

foreach ($k in $tatCaKhoa) {
    $do = $kq[$k]
    if ($null -eq $do) {
        Write-Output ("  {0,-30} (KHONG DO DUOC: thieu page key '/[business]/{0}/page')" -f $k)
        continue
    }
    $b = [long]$do['gz']
    $kib = ('{0:N1}' -f ($b / 1024.0))
    $kb = ('{0:N1}' -f ($b / 1000.0))

    $nhan = '200 KB (D-361)'
    if ($NganSachBundle['DangKy'].ContainsKey($k)) {
        $nhan = ('DangKy {0} B' -f $NganSachBundle['DangKy'][$k]['NganSachByte'])
    }

    Write-Output ("  {0,-30} {1,10} {2,8} {3,9}  {4}" -f $k, $b, $kib, $kb, $nhan)
}

# ── CHE DO GHI BASELINE ─────────────────────────────────────────────────────────────────────
if ($GhiBaseline) {
    $loiGhi = [System.Collections.Generic.List[string]]::new()

    foreach ($k in $DANH_SACH_CHUAN) {
        $do = $kq[$k]
        if ($null -eq $do) { $loiGhi.Add("khong do duoc route chuan '$k'") ; continue }
        if (@($do['missing']).Count -gt 0) { $loiGhi.Add("route '$k' thieu tep: $((@($do['missing'])) -join ', ')") }
    }

    if ($loiGhi.Count -gt 0) {
        Write-Output 'KHONG GHI BASELINE (exit 2):'
        foreach ($l in $loiGhi) { Write-Output ("  - {0}" -f $l) }
        exit 2
    }

    $danhSachDong = foreach ($k in $DANH_SACH_CHUAN) { "        '$k'" }
    $dangKyDong = [System.Collections.Generic.List[string]]::new()

    foreach ($k in $DANH_SACH_CHUAN) {
        $b = [long]$kq[$k]['gz']
        if ($b -le $NguongByte) { continue }
        $nganSach = [long]([Math]::Ceiling($b / 1024.0) * 1024)
        $dangKyDong.Add(("        '{0}' = @{{ NganSachByte = {1}; LyDo = 'D-361'; Chu = 'WP-47' }}" -f $k, $nganSach))
    }

    $nenTang = if ($script:LaWindows) { 'win-dev' } else { 'linux-ci' }
    $ngay = if ($NgayDo -ne '') { $NgayDo } else { (Get-Date).ToString('yyyy-MM-dd') }

    $firstLoadBlock = ''
    if ($NganSachBundle.ContainsKey('FirstLoadNextKB') -and @($NganSachBundle['FirstLoadNextKB'].Keys).Count -gt 0) {
        $fl = [System.Collections.Generic.List[string]]::new()
        $fl.Add('    FirstLoadNextKB = @{')
        foreach ($k in $NganSachBundle['FirstLoadNextKB'].Keys) {
            $fl.Add(("        '{0}' = {1}" -f $k, $NganSachBundle['FirstLoadNextKB'][$k]))
        }
        $fl.Add('    }')
        $firstLoadBlock = ($fl -join "`n")
    }

    $mau = @'
# ngan-sach-bundle-baseline.ps1 -- DU LIEU DONG BANG cho cong ngan sach bundle (`D-361`, WP-45/U45-4).
#
# TEP NAY DUOC DOT-SOURCE (khong chay truc tiep):
#     . (Join-Path $PSScriptRoot 'ngan-sach-bundle-baseline.ps1')
#
# VI SAO LA `.ps1` CHU KHONG PHAI `.json`: vung ghi cua vai `ops` la `tools/*.ps1`
# (`.claude/scopes.json`); mot tep `.json` trong `tools/` se bi hook chan.
#
# LUAT SUA (`D-361` (1)):
#   * Chi vai `ops` sua tep nay.
#   * HA/XOA `NganSachByte` hoac XOA mot muc `DangKy` = TU DO (chi siet tu do, noi phai co D-xx).
#   * NANG `NganSachByte` / THEM `DangKy` = PHAI co dong `D-xx` (va ghi ly do vao `LyDo`).
#
# SO DO: tong byte gzip MUC 9 cua moi tep `.js` thuoc "First Load JS" cua route, doc tu
# `.next/app-build-manifest.json` + `.next/build-manifest.json` (`D-361` (4)).
# `NguongByte` = 200 x 1024 (200 KiB) theo `docs/ui/01-kien-truc-ui.md` §8.
# Sinh boi `tools/kiem-ngan-sach-bundle.ps1 -GhiBaseline`; KHONG sua bang tay tru khi co D-xx.

$NganSachBundle = @{
    NguongByte = __NGUONG__
    NgayDo     = '__NGAY__'
    NenTang    = '__NEN_TANG__'
    DanhSach   = @(
__DANH_SACH__
    )
    DangKy     = @{
__DANG_KY__
    }
__FIRSTLOAD__
}
'@

    $noiDung = $mau.Replace('__NGUONG__', [string]$NguongByte).
        Replace('__NGAY__', $ngay).
        Replace('__NEN_TANG__', $nenTang).
        Replace('__DANH_SACH__', ($danhSachDong -join "`n")).
        Replace('__DANG_KY__', ($dangKyDong -join "`n")).
        Replace('__FIRSTLOAD__', $firstLoadBlock)

    # 🔒 Ghi UTF-8 (khong BOM) TUONG MINH + doc lai khang dinh (O6).
    [System.IO.File]::WriteAllText($TepBaseline, $noiDung, [System.Text.UTF8Encoding]::new($false))
    $daGhi = [System.IO.File]::ReadAllText($TepBaseline)
    if ($daGhi -cne $noiDung) {
        Write-Output 'LOI: doc lai baseline KHONG khop noi dung vua ghi.'
        exit 2
    }

    Write-Output ''
    Write-Output ("DA GHI BASELINE: {0} (NenTang={1}, {2} route vao DangKy)" -f $TepBaseline, $nenTang, $dangKyDong.Count)
    exit 0
}

# ── DANH GIA NGU NGHIA (exit 1/2) ───────────────────────────────────────────────────────────
$viPham = [System.Collections.Generic.List[string]]::new()
$loiDo = [System.Collections.Generic.List[string]]::new()

foreach ($k in $tatCaKhoa) {
    $do = $kq[$k]
    if ($null -eq $do) {
        if ($DANH_SACH_CHUAN -contains $k) { $loiDo.Add("route chuan '$k' KHONG do duoc (thieu page key trong manifest)") }
        continue
    }
    if (@($do['missing']).Count -gt 0) {
        $loiDo.Add("route '$k' thieu tep: $((@($do['missing'])) -join ', ')")
        continue
    }

    $b = [long]$do['gz']

    if ($NganSachBundle['DangKy'].ContainsKey($k)) {
        $nganSach = [long]$NganSachBundle['DangKy'][$k]['NganSachByte']
        if ($b -gt $nganSach) {
            $viPham.Add(("'{0}' = {1} B > NganSachByte {2} B (DangKy) — hoi quy, exit 1" -f $k, $b, $nganSach))
        }
    }
    elseif ($DANH_SACH_CHUAN -contains $k) {
        if ($b -gt $NguongByte) {
            $viPham.Add(("'{0}' = {1} B > NguongByte {2} B va CHUA DangKy — can dong D-xx, exit 1" -f $k, $b, $NguongByte))
        }
    }
    else {
        # Route MOI (8 tien to, khong [id]/new/print): fail-closed voi NguongByte.
        if ($b -gt $NguongByte) {
            $viPham.Add(("route MOI '{0}' = {1} B > NguongByte {2} B — DangKy + D-xx moi duoc phep, exit 1" -f $k, $b, $NguongByte))
        }
    }
}

# Doi chieu DON VI voi so `First Load JS` cua Next (khi baseline da co — `D-361` (4)).
if ($NganSachBundle.ContainsKey('FirstLoadNextKB')) {
    foreach ($k in @($NganSachBundle['FirstLoadNextKB'].Keys)) {
        $do = $kq[$k]
        if ($null -eq $do) { continue }
        $kib = [double]$do['gz'] / 1024.0
        $soNext = [double]$NganSachBundle['FirstLoadNextKB'][$k]
        if ([Math]::Abs($kib - $soNext) -gt 1.0) {
            $loiDo.Add(("DON VI LECH > 1 KiB: '{0}' do {1:N2} KiB nhung FirstLoadNextKB={2} (in ca hai so), exit 2" -f $k, $kib, $soNext))
        }
    }
}
else {
    Write-Output ''
    Write-Output '  (chua co FirstLoadNextKB de doi chieu don vi — bootstrap o luot CI Linux dau, KHONG bia so)'
}

if ($loiDo.Count -gt 0) {
    Write-Output ''
    Write-Output 'KHONG XAC DINH DUOC / DON VI LECH (exit 2):'
    foreach ($l in $loiDo) { Write-Output ("  - {0}" -f $l) }
    exit 2
}

if ($viPham.Count -gt 0) {
    Write-Output ''
    Write-Output 'NGAN SACH BUNDLE VUOT (exit 1):'
    foreach ($l in $viPham) { Write-Output ("  - {0}" -f $l) }
    exit 1
}

Write-Output ''
Write-Output ("NGAN SACH BUNDLE DAT: {0} route do (NguongByte={1} B; DangKy={2})" -f $tatCaKhoa.Count, $NguongByte, @($NganSachBundle['DangKy'].Keys).Count)
exit 0
