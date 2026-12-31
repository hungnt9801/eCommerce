# N334 - WP-33 lat 8: lo doi chung am. ASCII, pwsh 7. Chay noi tiep tung dot bien bang tools/agents/negative-control.ps1.
#
#   pwsh -File tools/probe-n334-nc.ps1                 chay ca lo (tach roi)
#   pwsh -File tools/probe-n334-nc.ps1 -Kiem           chi kiem moi chuoi -Find xuat hien dung 1 lan, khong chay
#   pwsh -File tools/probe-n334-nc.ps1 -Chi NC-297     chay mot so ca (noi vao tong ket)
#   pwsh -File tools/probe-n334-nc.ps1 -Tu NC-320      chay tiep tu mot ca (noi vao tong ket)
#
# Ket qua trong artifacts/agents/tu-dong: n334-nc.log (tong ket), n334-nc.exit (0 = moi ca do roi xanh),
# n334-nc-<ma>.log (tung ca). Bang chung ghi vao docs/tests/REP-003-testplan.md muc "Negative control".
# Neu bi cat giua chung: `git status --short modules` va `git checkout -- <dung tep dang dot bien>`.
[CmdletBinding()]
param(
    [switch]$Kiem,
    [string[]]$Chi,
    [string]$Tu
)

$ErrorActionPreference = 'Stop'
$utf8 = [Text.UTF8Encoding]::new($false)
$goc = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Set-Location -LiteralPath $goc
$nc = Join-Path $goc 'tools/agents/negative-control.ps1'
$testplan = 'docs/tests/REP-003-testplan.md'
$thuMuc = Join-Path $goc 'artifacts/agents/tu-dong'
$tongKet = Join-Path $thuMuc 'n334-nc.log'
$maThoat = Join-Path $thuMuc 'n334-nc.exit'

$R = 'modules/Reporting'
$TinhVQ = "$R/eCommerce.Reporting.Domain/BaoCao/TinhVongQuay.cs"
$KyVQ = "$R/eCommerce.Reporting.Domain/BaoCao/KyVongQuay.cs"
$TapVQ = "$R/eCommerce.Reporting.Domain/BaoCao/TapNgayVongQuay.cs"
$CaiDat = "$R/eCommerce.Reporting.Domain/ReportingSettingDefinitionProvider.cs"
$DocVQ = "$R/eCommerce.Reporting.Application/BoGhi/DocVongQuay.cs"
$GhiVQ = "$R/eCommerce.Reporting.Application/BoGhi/BoGhiVongQuay.cs"
$SoVQ = "$R/eCommerce.Reporting.Application/BoSo/BoSoVongQuay.cs"
$LanVQ = "$R/eCommerce.Reporting.Application/LanVongQuay.cs"
$Worker = "$R/eCommerce.Reporting.Application/ReportInventoryDailyWorker.cs"
$DoiChieu = "$R/eCommerce.Reporting.Application/DoiChieuBaoCaoService.cs"
$Admin = "$R/eCommerce.Reporting.Application/ReportAdminAppService.cs"
$CongVQ = "$R/eCommerce.Reporting.EntityFrameworkCore/CongGhiVongQuay.cs"
$ChenLo = "$R/eCommerce.Reporting.EntityFrameworkCore/ChenLo.cs"

function U([string]$loc) { "dotnet test test/eCommerce.Tests --filter FullyQualifiedName~$loc" }
function I([string]$ca) { "dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.$ca" }
function C($id, $tep, $tim, $thay, $lenh, $moTa) {
    [pscustomobject]@{ Id = $id; Tep = $tep; Tim = $tim; Thay = $thay; Lenh = $lenh; MoTa = $moTa }
}

$cacCa = @(
    # -- Unit: cong thuc va phan loai ------------------------------------------------------------
    C 'NC-297' $TinhVQ '{ } n when n <= nguong.Nhanh => MovementClass.Fast,' '{ } n when n < nguong.Nhanh => MovementClass.Fast,' (U 'Rep003VongQuayTests.D752_i_') 'lat 8 D-752 (i): nguong Fast <= thanh <'
    C 'NC-298' $TinhVQ '{ } n when n <= nguong.TrungBinh => MovementClass.Moving,' '{ } n when n < nguong.TrungBinh => MovementClass.Moving,' (U 'Rep003VongQuayTests.D752_i_') 'lat 8 D-752 (i): nguong Moving <= thanh <'
    C 'NC-299' $TinhVQ '{ } n when n <= nguong.Cham => MovementClass.Slow,' '{ } n when n < nguong.Cham => MovementClass.Slow,' (U 'Rep003VongQuayTests.D752_i_') 'lat 8 D-752 (i): nguong Slow <= thanh <'
    C 'NC-300' $TinhVQ 'if (closingQty > 0m && decimal.Compare(saleQty, 0m) == 0)' 'if (closingQty < 0m && decimal.Compare(saleQty, 0m) == 0)' (U 'Rep003VongQuayTests.D576_4_') 'lat 8 D-576 (4): bo nhanh Dead theo so luong'
    C 'NC-301' $TinhVQ 'var dau = decimal.Compare(openingQty, 0m) == 0 ? 0m : openingValue;' 'var dau = openingValue;' (U 'Rep003VongQuayTests.TC28_iv_') 'lat 8 D-576 (2): so luong 0 khong con gia tri 0'
    C 'NC-302' $TinhVQ 'decimal.Round(2m * cogs!.Value / (dau.Value + cuoi.Value), 6' 'decimal.Round(cogs!.Value / (dau.Value + cuoi.Value), 6' (U 'Rep003VongQuayTests.TC28_i_') 'lat 8 TC-28 (i): sai cong thuc vong quay'
    C 'NC-303' $TinhVQ '(int)decimal.Round(soNgayKy / v, 0, MidpointRounding.AwayFromZero)' '(int)(soNgayKy / v)' (U 'Rep003VongQuayTests.TC28_vii_') 'lat 8 TC-28 (vii): cat thay vi lam tron ngay ton'
    C 'NC-304' $TinhVQ 'thieu ? null : cogs,' 'cogs,' (U 'Rep003VongQuayTests.TC13_D576_3_') 'lat 8 D-576 (3): gia von van ghi khi thieu gia tri'
    C 'NC-305' $TinhVQ 'ban.Where(x => x.KhoId is null)' 'ban.Where(x => x.KhoId == Guid.Empty)' (U 'Rep003VongQuayTests.TC55_D724_') 'lat 8 D-724: bo qua dong ban trong kho'
    C 'NC-306' $TinhVQ '|| x.CuoiKy is null || x.DauKyChuaBiet;' '|| x.DauKyChuaBiet;' (U 'Rep003VongQuayTests.D576_thieu_anh_cuoi_ky') 'lat 8 5.4: thieu anh cuoi ky khong con la thieu'
    C 'NC-307' $TinhVQ '|| x.CuoiKy is null || x.DauKyChuaBiet;' '|| x.CuoiKy is null;' (U 'Rep003VongQuayTests.D753_') 'lat 8 D-753: bo co dau ky chua biet'
    # -- Unit: ky va tap o ------------------------------------------------------------------------
    C 'NC-308' $KyVQ 'if (ngay.Month % 3 == 0)' 'if (ngay.Month % 4 == 0)' (U 'Rep003VongQuayTests.BR002_D723_') 'lat 8 D-723: sai thang cuoi quy'
    C 'NC-309' $TapVQ 'ketThucThieuDong.Where(x => x < homNay)' 'ketThucThieuDong.Where(x => x <= homNay)' (U 'Rep003VongQuayTests.D723_4_') 'lat 8 D-723 (4): nhan ky ket thuc hom nay'
    C 'NC-310' $TapVQ 'for (var ngay = doi.Min(); ngay < homNay; ngay = ngay.AddDays(1))' 'for (var ngay = doi.Min(); ngay <= homNay; ngay = ngay.AddDays(1))' (U 'Rep003VongQuayTests.D723_4_') 'lat 8 D-723 (4): ngay doi cham ky dang chay'
    C 'NC-311' $TapVQ 'x >= ky.Tu.AddDays(-1) && x <= ky.Den' 'x >= ky.Tu && x <= ky.Den' (U 'Rep003VongQuayTests.D723_anh_ton_vua_ghi_') 'lat 8 5.4: anh ton Tu-1 khong cham ky'
    C 'NC-312' $TapVQ 'var cacNgay = tap.Where(x => LuatKyChot.TimKy(kyChot, x) is null).ToList();' 'var cacNgay = tap.ToList();' (U 'Rep003VongQuayTests.D723_1_') 'lat 8 D-723 (1): khong bo o cua ky da chot'
    C 'NC-313' $CaiDat '&& so[0] > 0 && so[1] > so[0] && so[2] > so[1])' '&& so[0] > 0 && so[1] >= so[0] && so[2] > so[1])' (U 'Rep003VongQuayTests.D752_setting_') 'lat 8 D-752: nhan nguong khong tang dan'
    # -- Unit: doc nguon va D-753 -----------------------------------------------------------------
    C 'NC-314' $DocVQ 'anhBatDauGiuaKy && x.NgayDau == ngayBatDau);' 'anhBatDauGiuaKy);' (U 'Rep003VongQuayGhiSoTests.D753_ii_') 'lat 8 D-753: bo dieu kien dung ngay F'
    C 'NC-315' $DocVQ 'return await _soCai.GetEarliestOccurredAsync(DateTime.UnixEpoch, dauNgayUtc, ct) is not null;' 'return await _soCai.GetEarliestOccurredAsync(DateTime.UnixEpoch, dauNgayUtc, ct) is not null || true;' (U 'Rep003VongQuayGhiSoTests.D753_iii_') 'lat 8 D-753: bo dieu kien so cai'
    C 'NC-316' $DocVQ '&& ngayBatDau > ky.Tu' '&& ngayBatDau >= ky.Tu' (U 'Rep003VongQuayGhiSoTests.D753_iv_F_bang_') 'lat 8 D-753: F = PeriodStart bi coi la giua ky'
    C 'NC-317' $DocVQ 'var anhBatDauGiuaKy = truocKy.Count == 0 &&' 'var anhBatDauGiuaKy = truocKy.Count >= 0 &&' (U 'Rep003VongQuayGhiSoTests.D753_iv_tenant_') 'lat 8 D-753: bo dieu kien khong co anh truoc ky'
    C 'NC-318' $DocVQ 'NgayKinhDoanh.BatDauUtc(ngay, _tuyChon.Value.GioLechUtc)' 'NgayKinhDoanh.BatDauUtc(ngay, 0)' (U 'Rep003VongQuayGhiSoTests.D753_i_moi_') 'lat 8 D-753: moc truoc F theo gio UTC'
    C 'NC-319' $DocVQ 'if (tonDauNgay.Any(x => decimal.Compare(x, 0m) != 0))' 'if (tonDauNgay.Any(x => false))' (U 'Rep003VongQuayGhiSoTests.D753_i_ban_') 'lat 8 D-753: bo ve ton dau ngay F khac 0'
    C 'NC-320' $DocVQ 'var truocKy = await DocCuoiNgayAsync(ky.Tu.AddDays(-1), ct);' 'var truocKy = await DocCuoiNgayAsync(ky.Tu, ct);' (U 'Rep003VongQuayGhiSoTests.D576_2_so_du_') 'lat 8 D-576 (2): so du dau lay sai anh'
    # -- Unit: bo ghi ------------------------------------------------------------------------------
    C 'NC-321' $GhiVQ 'DeleteDirectAsync(x => x.PeriodEnd == ngay, ct)' 'DeleteDirectAsync(x => x.PeriodStart == ngay, ct)' (U 'Rep003VongQuayGhiSoTests.TC54_i_') 'lat 8 D-723 (2): xoa o theo PeriodStart'
    C 'NC-322' $GhiVQ 'LuatKyChot.ChanNeuDaChot(kyChot, ngay);' 'LuatKyChot.ChanNeuDaChot([], ngay);' (U 'Rep003VongQuayGhiSoTests.TC54_ii_') 'lat 8 BR-002: bo ghi khong chan ky da chot'
    C 'NC-323' $GhiVQ 'await _khoa.GiuOAsync(Projection, ngay, ct);' 'await Task.CompletedTask;' (U 'Rep003VongQuayGhiSoTests.TC54_ii_') 'lat 8 khoa 3204: bo khoa o'
    # -- Unit: bo so -------------------------------------------------------------------------------
    C 'NC-324' $SoVQ 'if (nguon is { DaysOfInventory: null })' 'if (nguon is not null)' (U 'Rep003VongQuayGhiSoTests.D752_ii_') 'lat 8 D-752: luon so MovementClass'
    C 'NC-325' $SoVQ 'if (nguon is { DaysOfInventory: null })' 'if (nguon is { DaysOfInventory: -1 })' (U 'Rep003VongQuayGhiSoTests.D752_iii_') 'lat 8 D-752: bo han phep so MovementClass'
    C 'NC-326' $SoVQ 'if (soCo != ky.Dong.Count)' 'if (soCo > ky.Dong.Count)' (U 'Rep003VongQuayGhiSoTests.TC54_v_') 'lat 8 D-723 (3): thieu dong khong con la lech'
    C 'NC-327' $SoVQ 'foreach (var x in daLuu.Values.OrderBy(x => x.KhoId)' 'foreach (var x in daLuu.Values.Take(0).OrderBy(x => x.KhoId)' (U 'Rep003VongQuayGhiSoTests.D723_dong_thua_') 'lat 8 BR-008: bo dong thua'
    C 'NC-328' $SoVQ 'if (ngay >= NgayKinhDoanh.TuUtc(' 'if (ngay > NgayKinhDoanh.TuUtc(' (U 'Rep003VongQuayGhiSoTests.D723_4_') 'lat 8 D-723 (4): so ca ngay hom nay'
    C 'NC-329' $SoVQ '$"{k.TienTo}:{kho:N}:{sku}:{cot}"' '$"{kho:N}:{sku}:{cot}"' (U 'Rep003VongQuayGhiSoTests.BR008_D752_iv_') 'lat 8 5.6: FactKey mat tien to loai ky'
    C 'NC-330' $SoVQ 'Cot(RepMismatchKind.GiaTri, nameof(DongVongQuay.DaysOfInventory), nguon?.DaysOfInventory, co.DaysOfInventory);' ';' (U 'Rep003VongQuayGhiSoTests.BR008_D752_iv_') 'lat 8 D-752 (iv): khong so DaysOfInventory'
    C 'NC-331' $SoVQ 'a is null && b is null' 'a is null || b is null' (U 'Rep003VongQuayGhiSoTests.BR009_D728_') 'lat 8 BR-009: mot ve trong coi la khop'
    # -- Unit: lan dem, worker, cong tac ------------------------------------------------------------
    C 'NC-332' $LanVQ 'RepProjection.TonKhoNgay), ngayNhip, gioLech)' 'RepProjection.TonKhoNgay), ngayNhip.AddDays(-1), gioLech)' (U 'Rep003VongQuayLanTests.D740_anh_ton_') 'lat 8 5.3: khong cho anh ton dem nay'
    C 'NC-333' $LanVQ 'if (!daCo && await' 'if (daCo && await' (U 'Rep003VongQuayLanTests.D723_lan_dau_') 'lat 8 5.4: khong tinh ky thieu dong'
    C 'NC-334' $LanVQ 'ngay <= x.CheckpointDate!.Value; ngay = ngay.AddDays(1))' 'ngay <= x.CheckpointDate!.Value.AddDays(5); ngay = ngay.AddDays(1))' (U 'Rep003VongQuayLanTests.D723_chi_tinh_toi_checkpoint_') 'lat 8 5.4: tinh qua checkpoint cua luot anh ton'
    C 'NC-335' $LanVQ 'x.JobName == RepRunLog.TenJob.Aggregate || x.JobName == RepRunLog.TenJob.Rebuild' 'x.JobName == RepRunLog.TenJob.Aggregate' (U 'Rep003VongQuayLanTests.D723_anh_ton_vua_ghi_') 'lat 8 5.4: bo qua luot rebuild anh ton'
    C 'NC-336' $LanVQ 'x.AggregatedAtUtc >= dauCuaSo)' 'x.AggregatedAtUtc >= batDau)' (U 'Rep003VongQuayLanTests.D723_o_doanh_thu_') 'lat 8 5.4: gia von doi khong cham ky'
    C 'NC-337' $LanVQ 'if (ketQua.Status != RepRunStatus.Succeeded)' 'if (ketQua.Status == RepRunStatus.Running)' (U 'Rep003VongQuayLanTests.Ghi_loi__') 'lat 8 5.3: moc tien khi luot loi'
    C 'NC-338' $LanVQ 'if (LanTongHop.BayGio(_dongHo) < hanKhung)' 'if (LanTongHop.BayGio(_dongHo) <= DateTime.MaxValue)' (U 'Rep003VongQuayLanTests.D740_het_khung_') 'lat 8 D-740: chay ngoai khung gio'
    C 'NC-339' $Worker 'await ChayLanVongQuayAsync(goc, tenantId, ngayNhip, hanKhung);' 'await Task.CompletedTask;' (U 'ReportInventoryDailyWorkerTests.VongQuay_chay_sau_anh_ton_') 'lat 8: worker khong goi lan vong quay'
    C 'NC-340' $DoiChieu 'RepProjection.BanHang, RepProjection.TonKho, RepProjection.TonKhoNgay, RepProjection.VongQuay,' 'RepProjection.BanHang, RepProjection.TonKho, RepProjection.TonKhoNgay,' (U 'RepVanHanhAppServiceTests.TC46_doi_chieu_khong_chi_dinh__') 'lat 8 R4: danh sach mac dinh thieu VongQuay'
    C 'NC-341' $Admin 'if (input.Projection is RepProjection.TonKhoNgay or RepProjection.VongQuay)' 'if (input.Projection is RepProjection.TonKhoNgay)' (U 'RepVanHanhAppServiceTests.REP003_R5_rebuild_toi_hom_nay_') 'lat 8 D-723 (4): rebuild VongQuay toi hom nay'
    # -- PostgreSQL that: doi chung am cua D-723/D-724/D-752/D-753 muc 6, cong ghi, pool --------------
    C 'NC-342' $GhiVQ 'DeleteDirectAsync(x => x.PeriodEnd == ngay, ct)' 'DeleteDirectAsync(x => x.PeriodStart == ngay, ct)' (I 'TC54_i_D723_') 'lat 8 (PG) D-723 (i): xoa o theo PeriodStart'
    C 'NC-343' $DoiChieu 'RepProjection.BanHang, RepProjection.TonKho, RepProjection.TonKhoNgay, RepProjection.VongQuay,' 'RepProjection.BanHang, RepProjection.TonKho, RepProjection.TonKhoNgay,' (I 'TC54_ii_iii_') 'lat 8 (PG) D-723 (iii): chot ky khong so VongQuay'
    C 'NC-344' $SoVQ 'if (nguon is { DaysOfInventory: null })' 'if (nguon is not null)' (I 'D752_ii_iv_') 'lat 8 (PG) D-752 (ii): luon so MovementClass'
    C 'NC-345' $SoVQ 'if (nguon is { DaysOfInventory: null })' 'if (nguon is { DaysOfInventory: -1 })' (I 'D752_iii_') 'lat 8 (PG) D-752 (iii): bo han phep so MovementClass'
    C 'NC-346' $TinhVQ '|| x.CuoiKy is null || x.DauKyChuaBiet;' '|| x.CuoiKy is null;' (I 'D753_i_ii_v_vi_') 'lat 8 (PG) D-753 (i): bo co dau ky chua biet'
    C 'NC-347' $DocVQ 'anhBatDauGiuaKy && x.NgayDau == ngayBatDau);' 'anhBatDauGiuaKy);' (I 'D753_i_ii_v_vi_') 'lat 8 (PG) D-753 (ii): bo dieu kien dung ngay F'
    C 'NC-348' $DocVQ 'return await _soCai.GetEarliestOccurredAsync(DateTime.UnixEpoch, dauNgayUtc, ct) is not null;' 'return await _soCai.GetEarliestOccurredAsync(DateTime.UnixEpoch, dauNgayUtc, ct) is not null || true;' (I 'D753_iii_') 'lat 8 (PG) D-753 (iii): bo dieu kien so cai'
    C 'NC-349' $TinhVQ 'ban.Where(x => x.KhoId is null)' 'ban.Where(x => x.KhoId == Guid.Empty)' (I 'TC55_D724_') 'lat 8 (PG) D-724: bo qua dong ban trong kho'
    C 'NC-350' $CongVQ 'Cot("DaysOfInventory", "integer", x => x.DaysOfInventory),' 'Cot("DaysOfInventory", "integer", x => (int?)x.CoveredDays),' (I 'Lat8_cong_ghi_vong_quay__doc_lai_') 'lat 8 (PG) cong ghi: sai cot DaysOfInventory'
    C 'NC-351' $CongVQ '[ChenLo.CotTenant, .. CotMang.Select(x => x.Ten)];' '[.. CotMang.Select(x => x.Ten)];' (I 'Lat8_cong_ghi_vong_quay__doc_lai_') 'lat 8 (PG) cong ghi: CacCot thieu TenantId'
    C 'NC-352' $ChenLo 'if (dong.Any(x => x.TenantId != tenantId))' 'if (dong.Any(x => false))' (I 'Lat8_cong_ghi_vong_quay__ngoai_giao_dich_') 'lat 8 (PG) cong ghi: nhan dong tenant khac'
    C 'NC-353' $DoiChieu 'bo.BatDocTruoc(den);' '_ = den;' (I 'D746_pool_day_') 'lat 8 (PG) D-746: chot ky doc tuan tu (pool day van chot)'
)

if ($Chi) { $cacCa = @($cacCa | Where-Object { $Chi -contains $_.Id }) }
if ($Tu) { $cacCa = @($cacCa | Where-Object { [int]($_.Id.Substring(3)) -ge [int]($Tu.Substring(3)) }) }

if ($Kiem) {
    $sai = 0
    foreach ($ca in $cacCa) {
        $vanBan = [IO.File]::ReadAllText((Join-Path $goc $ca.Tep), $utf8)
        $soLan = [regex]::Matches($vanBan, [regex]::Escape($ca.Tim)).Count
        if ($soLan -ne 1) { $sai++; Write-Output "$($ca.Id): -Find xuat hien $soLan lan trong $($ca.Tep)" }
    }
    Write-Output "Kiem $($cacCa.Count) ca, sai $sai."
    exit ([int]($sai -gt 0))
}

function Ghi([string]$dong) {
    Write-Output $dong
    [IO.File]::AppendAllText($tongKet, $dong + "`n", $utf8)
}

New-Item -ItemType Directory -Force -Path $thuMuc | Out-Null
Remove-Item -LiteralPath $maThoat -ErrorAction SilentlyContinue
if (-not $Chi -and -not $Tu) { Remove-Item -LiteralPath $tongKet -ErrorAction SilentlyContinue }
$ban = @(& git -C $goc status --porcelain -- modules src shared)
Ghi ("== N334 doi chung am: {0} ca, bat dau {1:yyyy-MM-dd HH:mm:ss}; ma nguon san pham ban: {2} ==" -f $cacCa.Count, (Get-Date), $ban.Count)

$soHong = 0
foreach ($ca in $cacCa) {
    $logCa = Join-Path $thuMuc "n334-nc-$($ca.Id).log"
    $dongHo = [Diagnostics.Stopwatch]::StartNew()
    $ra = @()
    $ma = -1
    try {
        $global:LASTEXITCODE = -1
        $ra = @(& $nc -File $ca.Tep -Find $ca.Tim -Replace $ca.Thay -TestCommand $ca.Lenh -Testplan $testplan -Id $ca.Id -MoTa $ca.MoTa 2>&1)
        $ma = $LASTEXITCODE
    }
    catch {
        $ra += "NGOAI LE: $($_.Exception.Message)"
    }

    [IO.File]::WriteAllText($logCa, (($ra | ForEach-Object { "$_" }) -join "`n") + "`n", $utf8)

    $maDo = '-'; $maXanh = '-'; $bienDich = 'khong'; $soDo = '?'; $soXanh = '?'
    foreach ($dong in $ra) {
        if ("$dong" -match '^\s*dot bien : exit (-?\d+) \(log (.+)\)$') {
            $maDo = $Matches[1]; $tepDo = $Matches[2]
            if (Test-Path -LiteralPath $tepDo) {
                $noiDung = [IO.File]::ReadAllText($tepDo, $utf8)
                if ($noiDung -match 'error (CS|MSB|NETSDK)\d+') { $bienDich = 'CO' }
                if ($noiDung -match 'Failed:\s+(\d+), Passed:\s+(\d+)') { $soDo = $Matches[1] }
                [IO.File]::AppendAllText($logCa, "`n===== LOG DO =====`n$noiDung", $utf8)
            }
        }
        elseif ("$dong" -match '^\s*khoi phuc: exit (-?\d+) \(log (.+)\)$') {
            $maXanh = $Matches[1]; $tepXanh = $Matches[2]
            if (Test-Path -LiteralPath $tepXanh) {
                $noiDung = [IO.File]::ReadAllText($tepXanh, $utf8)
                if ($noiDung -match 'Failed:\s+(\d+), Passed:\s+(\d+)') { $soXanh = $Matches[2] }
            }
        }
    }

    $dat = ($ma -eq 0 -and $bienDich -eq 'khong' -and $soDo -ne '?' -and $soDo -ne '0')
    if (-not $dat) { $soHong++ }
    Ghi ("{0} | {1} | script {2} | do exit {3} (Failed {4}) | xanh exit {5} (Passed {6}) | loi bien dich {7} | {8:N0} s" -f `
        $ca.Id, $(if ($dat) { 'DAT' } else { 'HONG' }), $ma, $maDo, $soDo, $maXanh, $soXanh, $bienDich, $dongHo.Elapsed.TotalSeconds)
}

$ban = @(& git -C $goc status --porcelain -- modules src shared)
Ghi ("== xong {0:yyyy-MM-dd HH:mm:ss}: {1} ca, hong {2}; ma nguon san pham ban: {3} {4} ==" -f (Get-Date), $cacCa.Count, $soHong, $ban.Count, ($ban -join '; '))
$maCuoi = [int]($soHong -gt 0 -or $ban.Count -gt 0)
[IO.File]::WriteAllText($maThoat, "$maCuoi`n", $utf8)
exit $maCuoi
