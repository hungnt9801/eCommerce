# probe-wp54-test-cong.ps1 - boc `test-cong-kiem.ps1 -ChiKiemMoc` cho negative control cua WP-54
# (docs/tests/WP-54-testplan.md: NC-2, NC-4, NC-10).
#
# Vi sao can boc: tren may dev Windows `-ChiKiemMoc` da exit 1 san vi hai ca hong CU (`B2`, `Y1`: launcher
# cuc bo + CRLF), nen `negative-control.ps1` khong phan biet duoc "do vi dot bien" voi "do san". Probe nay
# exit 0 CHI KHI: co dong tong ket, tong so ca >= -SoCaToiThieu va MOI ca hong deu nam trong -HongDaBiet.
# Them mot ca hong bat ky, thieu dong tong, hoac khong doc duoc ten ca hong => exit 1 (fail-closed).
# Cong that (CI Linux) KHONG dung tep nay: o do `test-cong-kiem.ps1` phai 0 ca hong.
[CmdletBinding()]
param(
    [string[]]$HongDaBiet = @('B2', 'Y1'),
    [int]$SoCaToiThieu = 84
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)

$ra = @(& pwsh -NoProfile -File (Join-Path $PSScriptRoot 'test-cong-kiem.ps1') -ChiKiemMoc)
$maCong = $LASTEXITCODE
$ra | ForEach-Object { Write-Output $_ }

$viTri = -1
$soDat = 0
$tong = 0
$soHong = 0
for ($i = 0; $i -lt $ra.Count; $i++) {
    if ("$($ra[$i])" -match 'TEST CONG KIEM:\s*(\d+)/(\d+) DAT\D+(\d+) HONG') {
        $viTri = $i
        $soDat = [int]$Matches[1]
        $tong = [int]$Matches[2]
        $soHong = [int]$Matches[3]
    }
}
if ($viTri -lt 0) {
    Write-Output ("PROBE WP54 TEST CONG: DO - khong thay dong tong ket (exit cua cong kiem = {0})" -f $maCong)
    exit 1
}

# Ten ca hong: cac dong `<dau> <MA>) ...` TRUOC dong tong ket (khoi lap lai sau dong tong khong tinh).
$hong = @()
for ($i = 0; $i -lt $viTri; $i++) {
    if ("$($ra[$i])" -match ('^\s{3}' + [char]::ConvertFromUtf32(0x1F6A8) + '\s+([A-Z]+[0-9]*[a-z]?)\)')) { $hong += $Matches[1] }
}

$la = @($hong | Where-Object { $HongDaBiet -cnotcontains $_ })
Write-Output ("PROBE WP54 TEST CONG: {0}/{1} DAT, hong = [{2}], hong NGOAI danh sach da biet = [{3}]" -f $soDat, $tong, ($hong -join ','), ($la -join ','))

if ($hong.Count -ne $soHong) {
    Write-Output ("PROBE WP54 TEST CONG: DO - doc duoc {0} ten ca hong nhung dong tong khai {1}" -f $hong.Count, $soHong)
    exit 1
}
if ($la.Count -gt 0 -or $tong -lt $SoCaToiThieu) { exit 1 }
exit 0
