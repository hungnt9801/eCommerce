# N335 - WP-33 lat 8b (D-754 (6)): doi chung am tren ma CHUA COMMIT cua be. ASCII, pwsh 7.
# tools/agents/negative-control.ps1 tu choi tep chua commit, nen script nay tu giu byte goc, ap dot bien, chay test
# (PHAI DO), tra byte goc trong finally, so SHA256, chay lai (PHAI XANH).
#
#   pwsh -File tools/probe-n335-nc.ps1          chay ca lo (tach roi)
#   pwsh -File tools/probe-n335-nc.ps1 -Kiem    chi kiem moi chuoi Tim xuat hien dung 1 lan
#
# Ket qua: artifacts/agents/tu-dong/n335-nc.log, n335-nc.exit (0 = moi ca do roi xanh), n335-nc-<ma>-{do,xanh}.log.
[CmdletBinding()]
param([switch]$Kiem)

$ErrorActionPreference = 'Stop'
$utf8 = [Text.UTF8Encoding]::new($false)
$goc = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Set-Location -LiteralPath $goc
$thuMuc = Join-Path $goc 'artifacts/agents/tu-dong'
$tongKet = Join-Path $thuMuc 'n335-nc.log'
$maThoat = Join-Path $thuMuc 'n335-nc.exit'
$A = 'modules/Reporting/eCommerce.Reporting.Application'

function I([string]$ca) { "dotnet test test/eCommerce.IntegrationTests --filter FullyQualifiedName~ReportingCongKyChotHostTests.$ca" }
function C($id, $tep, $tim, $thay, $lenh) { [pscustomobject]@{ Id = $id; Tep = $tep; Tim = $tim; Thay = $thay; Lenh = $lenh } }

$cacCa = @(
    C 'NC-354' "$A/TongHopBaoCaoService.cs" 'IReadOnlyRepository<OrderLine, Guid> dongDonHang,' 'IRepository<OrderLine, Guid> dongDonHang,' (I 'D754_i_')
    C 'NC-355' "$A/BoSo/BoSoBanHang.cs" 'IReadOnlyRepository<RptAggDailySales, Guid> agg,' 'IRepository<RptAggDailySales, Guid> agg,' (I 'D754_i_')
    C 'NC-356' "$A/ReportAdminAppService.cs" 'IReadOnlyRepository<RptAggDailySales, Guid> agg,' 'IRepository<RptAggDailySales, Guid> agg,' (I 'D754_ii_')
    C 'NC-357' "$A/BoSo/BoSoHieuSuatKenh.cs" 'IReadOnlyRepository<RptChannelDailyPerformance, Guid> o,' 'IRepository<RptChannelDailyPerformance, Guid> o,' (I 'D754_i_')
    C 'NC-358' "$A/BoNapDon.cs" 'var coFact = await dongSuKien.AsyncExecuter.ToListAsync(' 'var coFact = (await dongSuKien.GetListAsync(x => x.Nguon == NguonBaoCao.DonHang && x.BusinessDate == ngay, cancellationToken: ct)).Select(x => x.DocumentId).ToList(); _ = await dongSuKien.AsyncExecuter.ToListAsync(' (I 'D754_i_')
    # Tim rong = them tep la (tep chua co), tra lai = xoa tep.
    C 'NC-359' "$A/ZzNcDocDonLa.cs" '' "using System;`nusing eCommerce.Orders;`nusing Volo.Abp.Domain.Repositories;`n`nnamespace eCommerce.Reporting;`n`ninternal sealed class ZzNcDocDonLa(IReadOnlyRepository<Order, Guid> don)`n{`n    public object Don => don;`n}`n" 'dotnet test test/eCommerce.Tests --filter FullyQualifiedName~RepBatBienTests.TC02_TC76'
)

if ($Kiem) {
    $sai = 0
    foreach ($ca in $cacCa) {
        if ($ca.Tim -eq '') { if (Test-Path -LiteralPath $ca.Tep) { $sai++; Write-Output "$($ca.Id): tep la da ton tai" }; continue }
        $soLan = [regex]::Matches([IO.File]::ReadAllText((Join-Path $goc $ca.Tep), $utf8), [regex]::Escape($ca.Tim)).Count
        if ($soLan -ne 1) { $sai++; Write-Output "$($ca.Id): Tim xuat hien $soLan lan trong $($ca.Tep)" }
    }
    Write-Output "Kiem $($cacCa.Count) ca, sai $sai."
    exit ([int]($sai -gt 0))
}

function Ghi([string]$dong) { Write-Output $dong; [IO.File]::AppendAllText($tongKet, $dong + "`n", $utf8) }
function Chay([string]$lenh, [string]$tepLog) { & pwsh -NoProfile -Command $lenh *> $tepLog; return $LASTEXITCODE }
function Doc([string]$tepLog) {
    $t = [IO.File]::ReadAllText($tepLog, $utf8)
    $so = if ($t -match 'Failed:\s+(\d+), Passed:\s+(\d+)') { "Failed $($Matches[1]), Passed $($Matches[2])" } else { 'khong co tong ket' }
    [pscustomobject]@{ So = $so; BienDich = [bool]($t -match 'error (CS|MSB|NETSDK)\d+'); VanBan = $t }
}

New-Item -ItemType Directory -Force -Path $thuMuc | Out-Null
Remove-Item -LiteralPath $maThoat, $tongKet -ErrorAction SilentlyContinue
$truoc = (& git -C $goc diff -- modules src shared) -join "`n"
Ghi ("== N335 doi chung am: {0} ca, bat dau {1:HH:mm:ss} ==" -f $cacCa.Count, (Get-Date))

$soHong = 0
foreach ($ca in $cacCa) {
    $tep = Join-Path $goc $ca.Tep
    $them = $ca.Tim -eq ''
    $byteGoc = $null
    if (-not $them) { $byteGoc = [IO.File]::ReadAllBytes($tep) }
    elseif (Test-Path -LiteralPath $tep) { throw "Tep la da ton tai: $tep" }
    $logDo = Join-Path $thuMuc "n335-nc-$($ca.Id)-do.log"
    $logXanh = Join-Path $thuMuc "n335-nc-$($ca.Id)-xanh.log"
    try {
        if ($them) { [IO.File]::WriteAllText($tep, $ca.Thay, $utf8) }
        else {
            $vanBan = [IO.File]::ReadAllText($tep, $utf8)
            if ([regex]::Matches($vanBan, [regex]::Escape($ca.Tim)).Count -ne 1) { throw "$($ca.Id): Tim khong duy nhat" }
            $coBom = $byteGoc.Length -ge 3 -and $byteGoc[0] -eq 0xEF -and $byteGoc[1] -eq 0xBB -and $byteGoc[2] -eq 0xBF
            [IO.File]::WriteAllText($tep, $vanBan.Replace($ca.Tim, $ca.Thay), [Text.UTF8Encoding]::new($coBom))
        }
        $maDo = Chay $ca.Lenh $logDo
    }
    finally {
        if ($them) { Remove-Item -LiteralPath $tep -ErrorAction SilentlyContinue }
        else { [IO.File]::WriteAllBytes($tep, $byteGoc) }
    }

    $khop = if ($them) { -not (Test-Path -LiteralPath $tep) }
            else { [Convert]::ToHexString([IO.File]::ReadAllBytes($tep)) -eq [Convert]::ToHexString($byteGoc) }
    $maXanh = Chay $ca.Lenh $logXanh
    $do_ = Doc $logDo
    $xanh = Doc $logXanh
    $dat = $maDo -ne 0 -and -not $do_.BienDich -and $do_.So -match '^Failed [1-9]' -and $maXanh -eq 0 -and $khop
    if (-not $dat) { $soHong++ }
    Ghi ("{0} | {1} | do exit {2} ({3}; loi bien dich {4}) | xanh exit {5} ({6}) | byte goc khop {7}" -f `
        $ca.Id, $(if ($dat) { 'DAT' } else { 'HONG' }), $maDo, $do_.So, $do_.BienDich, $maXanh, $xanh.So, $khop)
    foreach ($d in ($do_.VanBan -split "`r?`n" | Where-Object { $_ -match 'Collection:|Assert\.\w+\(\) Failure|\[FAIL\]|^\s*\["|viPham|ZzNc' } | Select-Object -First 4)) { Ghi "    $($d.Trim())" }
}

$sau = (& git -C $goc diff -- modules src shared) -join "`n"
$nguyen = $truoc -ceq $sau -and -not (Test-Path -LiteralPath (Join-Path $goc "$A/ZzNcDocDonLa.cs"))
Ghi ("== xong {0:HH:mm:ss}: {1} ca, hong {2}; git diff ma san pham truoc/sau giong nhau: {3} ==" -f (Get-Date), $cacCa.Count, $soHong, $nguyen)
$maCuoi = [int]($soHong -gt 0 -or -not $nguyen)
[IO.File]::WriteAllText($maThoat, "$maCuoi`n", $utf8)
exit $maCuoi
