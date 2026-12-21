# shard-integration.ps1 - THU VIEN "MOT CHO" cho viec CHIA SHARD integration test (WP-54, W54-2a, D-591).
#
# Chi co HAM (khong co `param` cap tep) => nap an toan bang `. (Join-Path $PSScriptRoot 'shard-integration.ps1')`
# tu `kiem-tat-ca.ps1`, `ci-khang-dinh.ps1`, `test-cong-kiem.ps1`.
#
# THIET KE (arch WP-54 par.1.3-1.5, do cuc bo N278 B0.4):
#   G2 = collection `loyalty-host`, G3 = collection `wp53`, G1 = PHAN BU (filter phu dinh moi lop cua G2 va G3)
#   => lop/collection moi LUON roi vao G1 (xau nhat la lech tai, khong phai mat ca).
#   Danh sach lop cua G2/G3 SINH TU DONG tu nguon `[Collection("...")]` - khong chep tay vao script.
#
# KHONG NOI LONG: ham nay khong doi bat ky han cho nao (DbMigrator 5 phut, health Host, han cho ca).

<#
    NGUONG SO CA PASSED TOI THIEU CUA INTEGRATION (CHI TANG - CLAUDE.md par.3, "so ca chi tang").
    Dat o MOT cho duy nhat. Tang khi them ca integration; giam phai co ly do + nguoi duyet.
    Gia tri 829 = `dotnet test --list-tests` cua eCommerce.IntegrationTests luc N280 (825 ca cua N278
    + 4 ca `ShardBaoPhuTests`; do cuc bo, chua do tren CI).
#>
function Lay-NguongPassedIntegration {
    return 829
}

# Ten shard theo THU TU CO DINH (thu tu noi log + thu tu bao cao).
function Lay-TenCacShard {
    return @('G1', 'G2', 'G3')
}

<#
    QUET NGUON `test/eCommerce.IntegrationTests/**/*.cs` -> bang { ten collection -> [ten lop] }.
    - Ranh gioi theo LOP (khong theo tep): moi `[Collection("x")]` gan voi `class <Ten>` GAN NHAT sau no.
    - Lop `partial` nhieu tep: gop theo ten lop (loai trung); cung ten lop nhung KHAC collection => throw.
    - Bo chu thich (// va /* */) truoc khi quet de `[Collection]` nam trong chu thich khong tinh.
    - Doi so khong phai chuoi hang (vd `nameof`, hang so) => throw (fail-closed: khong phan loai duoc).
    - Bo qua thu muc bin/ obj/.
#>
function Lay-LopTheoCollection {
    param([Parameter(Mandatory)][string]$ThuMucNguon)

    if (-not (Test-Path -LiteralPath $ThuMucNguon)) {
        throw "Khong thay thu muc nguon test: $ThuMucNguon"
    }

    $sep = [IO.Path]::DirectorySeparatorChar
    $cacTep = @(Get-ChildItem -LiteralPath $ThuMucNguon -Filter '*.cs' -File -Recurse |
            Where-Object { $_.FullName -notmatch ([regex]::Escape("${sep}bin${sep}") + '|' + [regex]::Escape("${sep}obj${sep}")) } |
            Sort-Object FullName)

    $lopThuoc = @{}          # ten lop -> ten collection
    $bang = [ordered]@{}     # ten collection -> SortedSet lop

    foreach ($tep in $cacTep) {
        $van = [IO.File]::ReadAllText($tep.FullName, [Text.Encoding]::UTF8)
        $van = [regex]::Replace($van, '(?s)/\*.*?\*/', '')
        $van = [regex]::Replace($van, '(?m)//.*$', '')

        $cacKhop = [regex]::Matches($van, '(?m)^[ \t]*\[Collection\((?<arg>[^)]*)\)')
        foreach ($k in $cacKhop) {
            $arg = $k.Groups['arg'].Value.Trim()
            $ten = [regex]::Match($arg, '^"(?<n>[^"]+)"$')
            if (-not $ten.Success) {
                throw ("Khong phan loai duoc [Collection({0}) trong {1} (doi so khong phai chuoi hang) - fail-closed." -f $arg, $tep.Name)
            }

            $phanSau = $van.Substring($k.Index + $k.Length)
            $lop = [regex]::Match($phanSau, '\bclass\s+(?<c>[A-Za-z_][A-Za-z0-9_]*)')
            if (-not $lop.Success) {
                throw ("Khong tim thay 'class' sau [Collection(`"{0}`")] trong {1}" -f $ten.Groups['n'].Value, $tep.Name)
            }

            $tenCol = $ten.Groups['n'].Value
            $tenLop = $lop.Groups['c'].Value

            if ($lopThuoc.ContainsKey($tenLop) -and $lopThuoc[$tenLop] -ne $tenCol) {
                throw ("Lop {0} thuoc hai collection khac nhau: {1} va {2}" -f $tenLop, $lopThuoc[$tenLop], $tenCol)
            }

            $lopThuoc[$tenLop] = $tenCol
            if (-not $bang.Contains($tenCol)) { $bang[$tenCol] = [System.Collections.Generic.SortedSet[string]]::new([StringComparer]::Ordinal) }
            [void]$bang[$tenCol].Add($tenLop)
        }
    }

    $kq = [ordered]@{}
    foreach ($c in ($bang.Keys | Sort-Object)) { $kq[$c] = @($bang[$c]) }
    return $kq
}

<#
    SINH BO LOC 3 SHARD tu danh sach lop cua G2 va G3.
    G2/G3: `FullyQualifiedName~.<Lop>.|...` ; G1: `FullyQualifiedName!~.<Lop>.&...` (phan bu cua G2 hop G3).
    Dau cham HAI DAU bat buoc (khong co => `PostgreSqlLoyaltyHttp` khop nham `PostgreSqlLoyaltyHttpGhiTests`).
#>
function Tao-BoLocShard {
    param([string[]]$LopG2, [string[]]$LopG3)

    $g2 = @($LopG2 | Where-Object { $_ } | Sort-Object -Unique)
    $g3 = @($LopG3 | Where-Object { $_ } | Sort-Object -Unique)

    if ($g2.Count -eq 0) { throw 'Shard G2 (loyalty-host) khong co lop nao - khong tao duoc bo loc (fail-closed).' }
    if ($g3.Count -eq 0) { throw 'Shard G3 (wp53) khong co lop nao - khong tao duoc bo loc (fail-closed).' }

    $trung = @($g2 | Where-Object { $g3 -contains $_ })
    if ($trung.Count -gt 0) { throw ('Lop nam trong ca G2 va G3: ' + ($trung -join ', ')) }

    $bangG2 = ($g2 | ForEach-Object { 'FullyQualifiedName~.' + $_ + '.' }) -join '|'
    $bangG3 = ($g3 | ForEach-Object { 'FullyQualifiedName~.' + $_ + '.' }) -join '|'
    $bangG1 = (($g2 + $g3) | ForEach-Object { 'FullyQualifiedName!~.' + $_ + '.' }) -join '&'

    return [ordered]@{ G1 = $bangG1; G2 = $bangG2; G3 = $bangG3 }
}

# Dem so ca trong log `dotnet test --list-tests`: cac dong thut 4 dau cach SAU dong "The following Tests are available:".
function Dem-SoCaListTests {
    param([Parameter(Mandatory)][string]$DuongLog)

    if (-not (Test-Path -LiteralPath $DuongLog)) { return -1 }
    $thay = $false
    $n = 0
    foreach ($d in [IO.File]::ReadAllLines($DuongLog)) {
        if (-not $thay) {
            if ($d -match 'The following Tests are available') { $thay = $true }
            continue
        }
        if ($d -match '^\s{4}\S') { $n++ }
    }
    if (-not $thay) { return -1 }
    return $n
}

# So sanh tong `--list-tests`: N0 phai > 0, moi Ni > 0 va N1+N2+N3 = N0. Tra ve MANG loi (rong = dat).
function Kiem-TongSoCaListTests {
    param([int]$N0, [int[]]$NShard)

    $loi = @()
    if ($N0 -le 0) { $loi += "N0 (--list-tests khong filter) = $N0 - khong dem duoc (fail-closed)." }

    $i = 0
    foreach ($n in $NShard) {
        $i++
        if ($n -le 0) { $loi += "N$i (--list-tests shard $i) = $n - shard rong hoac khong dem duoc." }
    }

    $tong = 0
    foreach ($n in $NShard) { $tong += $n }
    if ($N0 -gt 0 -and $tong -ne $N0) {
        $loi += ("TONG --list-tests LECH: N1+N2+N3 = {0} nhung N0 = {1} (co ca khong thuoc shard nao, hoac thuoc hai shard)." -f $tong, $N0)
    }

    return @($loi)
}

# Doc cac dong ket qua `Passed!|Failed!  - Failed: x, Passed: y, Skipped: z, Total: t` cua mot log; CONG moi dong.
function Doc-KetQuaShard {
    param([Parameter(Mandatory)][AllowEmptyString()][string]$NoiDung)

    $mau = '(?m)^\s*(?:Passed|Failed)!\s+-\s+Failed:\s+(?<f>\d+),\s+Passed:\s+(?<p>\d+),\s+Skipped:\s+(?<s>\d+),\s+Total:\s+(?<t>\d+)'
    $cacDong = [regex]::Matches($NoiDung, $mau)
    $f = 0; $p = 0; $s = 0; $t = 0
    foreach ($m in $cacDong) {
        $f += [int]$m.Groups['f'].Value
        $p += [int]$m.Groups['p'].Value
        $s += [int]$m.Groups['s'].Value
        $t += [int]$m.Groups['t'].Value
    }

    return [pscustomobject]@{ SoDong = $cacDong.Count; Failed = $f; Passed = $p; Skipped = $s; Total = $t }
}

<#
    GOP KET QUA CAC SHARD (HAM THUAN). `Shards`: mang { Ten; Ma (exit); NoiDung (log shard) }.
    Do khi: bat ky shard exit != 0 · shard THIEU dong Passed!/Failed! (testhost chet - fail-closed) · Failed > 0 ·
    tong Passed < Nguong. Tra { Ok; Loi[]; Passed; Failed; Skipped; ShardDat; ShardTong; DongTong }.
#>
function Gop-KetQuaShard {
    param([object[]]$Shards, [int]$Nguong)

    $loi = @()
    $p = 0; $f = 0; $s = 0; $dat = 0

    foreach ($sh in $Shards) {
        $r = Doc-KetQuaShard -NoiDung ([string]$sh.NoiDung)
        $p += $r.Passed; $f += $r.Failed; $s += $r.Skipped

        $hopLe = $true
        if ($sh.Ma -ne 0) { $loi += ("shard {0}: exit {1} <> 0" -f $sh.Ten, $sh.Ma); $hopLe = $false }
        if ($r.SoDong -lt 1) { $loi += ("shard {0}: THIEU dong Passed!/Failed! (testhost chet? fail-closed)" -f $sh.Ten); $hopLe = $false }
        if ($r.Failed -gt 0) { $loi += ("shard {0}: Failed = {1}" -f $sh.Ten, $r.Failed); $hopLe = $false }
        if ($hopLe) { $dat++ }
    }

    if ($p -lt $Nguong) { $loi += ("Tong Passed = {0} < nguong {1} (so ca chi tang)." -f $p, $Nguong) }

    $n = @($Shards).Count
    return [pscustomobject]@{
        Ok        = ($loi.Count -eq 0)
        Loi       = @($loi)
        Passed    = $p
        Failed    = $f
        Skipped   = $s
        ShardDat  = $dat
        ShardTong = $n
        DongTong  = ("INTEGRATION SHARD: {0}/{1} shard, Passed {2}, Failed {3}, Skipped {4}" -f $dat, $n, $p, $f, $s)
    }
}

<#
    PHAN TICH log integration DA GOP (dung cho `ci-khang-dinh.ps1`).
    - Khong co dong `INTEGRATION SHARD` => log cu (mot dong Passed!): CoShard = $false, khong kiem them.
    - Co dong tong: M phai = N; so dong Passed!/Failed! phai = N; tong Passed/Failed cong tu cac dong phai khop dong tong;
      Failed = 0; N >= 1. Tra { CoShard; Loi[]; Passed; Failed; Skipped; SoDong; M; N; TomTat }.
#>
function Phan-Tich-LogIntegration {
    param([string]$NoiDung)

    $kq = [pscustomobject]@{ CoShard = $false; Loi = @(); Passed = 0; Failed = 0; Skipped = 0; SoDong = 0; M = 0; N = 0; TomTat = '' }
    if ([string]::IsNullOrEmpty($NoiDung)) { return $kq }

    $r = Doc-KetQuaShard -NoiDung $NoiDung
    $kq.Passed = $r.Passed; $kq.Failed = $r.Failed; $kq.Skipped = $r.Skipped; $kq.SoDong = $r.SoDong

    $tong = [regex]::Match($NoiDung, '(?m)^INTEGRATION SHARD:\s*(?<m>\d+)/(?<n>\d+) shard, Passed (?<p>\d+), Failed (?<f>\d+), Skipped (?<s>\d+)')
    if (-not $tong.Success) {
        $kq.TomTat = if ($r.SoDong -gt 0) { ("Passed! - Failed: {0}, Passed: {1}, Skipped: {2}" -f $r.Failed, $r.Passed, $r.Skipped) } else { '' }
        return $kq
    }

    $kq.CoShard = $true
    $kq.M = [int]$tong.Groups['m'].Value
    $kq.N = [int]$tong.Groups['n'].Value
    $loi = @()

    if ($kq.N -lt 1) { $loi += 'dong INTEGRATION SHARD co so shard = 0' }
    if ($kq.M -ne $kq.N) { $loi += ("chi {0}/{1} shard dat" -f $kq.M, $kq.N) }
    if ($r.SoDong -ne $kq.N) { $loi += ("co {0} dong Passed!/Failed! nhung dong tong khai {1} shard (thieu shard hoac log bi cat)" -f $r.SoDong, $kq.N) }
    if ($r.Passed -ne [int]$tong.Groups['p'].Value) { $loi += ("tong Passed cong tu cac dong = {0} <> dong tong {1}" -f $r.Passed, $tong.Groups['p'].Value) }
    if ($r.Failed -ne 0 -or [int]$tong.Groups['f'].Value -ne 0) { $loi += ("Failed khac 0 (cac dong: {0}, dong tong: {1})" -f $r.Failed, $tong.Groups['f'].Value) }

    $kq.Loi = @($loi)
    $kq.TomTat = ("Passed! - Failed: {0}, Passed: {1}, Skipped: {2} ({3}/{4} shard)" -f $r.Failed, $r.Passed, $r.Skipped, $kq.M, $kq.N)
    return $kq
}

# Boc doi so cho Start-Process (chung cho Windows + Linux): moi doi so nam trong dau nhay kep.
function Boc-DoiSo {
    param([string]$DoiSo)
    return '"' + $DoiSo.Replace('"', '\"') + '"'
}

<#
    CHAY CAC SHARD: moi shard MOT tien trinh `Tep @ThamSoCoSo --filter <f> --results-directory <d>`, log rieng
    `integration-<Ten>.log` (stdout + stderr). Toi da `SoSongSong` tien trinh cung luc (1 => tuan tu CUNG cac filter);
    CHO MOI shard xong (khong dung som). Tra mang { Ten; Filter; Ma; Log; NoiDung } THEO THU TU `Shards`.
    Khoi dong shard NANG truoc (dao nguoc thu tu) de giam wall khi SoSongSong < so shard.
#>
function Chay-CacShard {
    param(
        [object[]]$Shards,
        [string]$Tep,
        [string[]]$ThamSoCoSo,
        [string]$ThuMucLog,
        [int]$SoSongSong = 1
    )

    if ($SoSongSong -lt 1) { $SoSongSong = 1 }
    New-Item -ItemType Directory -Force -Path $ThuMucLog | Out-Null

    $cho = [System.Collections.Generic.Queue[object]]::new()
    $thuTu = @($Shards)
    [array]::Reverse($thuTu)
    foreach ($sh in $thuTu) { $cho.Enqueue($sh) }

    $dang = [System.Collections.Generic.List[object]]::new()
    $xong = @{}

    while ($cho.Count -gt 0 -or $dang.Count -gt 0) {
        while ($cho.Count -gt 0 -and $dang.Count -lt $SoSongSong) {
            $sh = $cho.Dequeue()
            $tepOut = Join-Path $ThuMucLog ("integration-{0}.out" -f $sh.Ten)
            $tepErr = Join-Path $ThuMucLog ("integration-{0}.err" -f $sh.Ten)
            $thuMucKq = Join-Path $ThuMucLog ("integ-{0}" -f $sh.Ten)

            $doiSo = @($ThamSoCoSo) + @('--filter', [string]$sh.Filter, '--results-directory', $thuMucKq)
            $doiSoBoc = @($doiSo | ForEach-Object { Boc-DoiSo $_ })

            $tienTrinh = Start-Process -FilePath $Tep -ArgumentList $doiSoBoc -NoNewWindow -PassThru `
                -RedirectStandardOutput $tepOut -RedirectStandardError $tepErr
            $null = $tienTrinh.Handle   # giu handle de doc duoc ExitCode sau khi thoat
            $dang.Add([pscustomobject]@{ Shard = $sh; Proc = $tienTrinh; Out = $tepOut; Err = $tepErr })
        }

        $conDang = [System.Collections.Generic.List[object]]::new()
        foreach ($d in $dang) {
            if ($d.Proc.HasExited) {
                $d.Proc.WaitForExit()
                $ma = $d.Proc.ExitCode
                $nd = ''
                if (Test-Path -LiteralPath $d.Out) { $nd += [IO.File]::ReadAllText($d.Out) }
                if ((Test-Path -LiteralPath $d.Err) -and (Get-Item -LiteralPath $d.Err).Length -gt 0) {
                    $nd += "`n----- stderr -----`n" + [IO.File]::ReadAllText($d.Err)
                }
                $duongLog = Join-Path $ThuMucLog ("integration-{0}.log" -f $d.Shard.Ten)
                [IO.File]::WriteAllText($duongLog, $nd, [Text.UTF8Encoding]::new($false))
                $xong[$d.Shard.Ten] = [pscustomobject]@{ Ten = $d.Shard.Ten; Filter = $d.Shard.Filter; Ma = $ma; Log = $duongLog; NoiDung = $nd }
            }
            else {
                $conDang.Add($d)
            }
        }
        $dang = $conDang

        if ($dang.Count -gt 0) { Start-Sleep -Milliseconds 500 }
    }

    return @($Shards | ForEach-Object { $xong[$_.Ten] })
}

<#
    DIEU PHOI BUOC INTEGRATION CHIA SHARD (kiem-tat-ca.ps1 buoc 4).
      1. Quet nguon -> lop G2/G3 -> bo loc G1/G2/G3 (in danh sach lop vao log shard).
      2. Dem `--list-tests`: N0 (khong filter) va N1..N3; N1+N2+N3 != N0 => DO, KHONG chay test.
      3. Chay cac shard (SoSongSong), cho MOI shard; gop; kiem exit / thieu dong / Failed / tong Passed >= Nguong.
      4. Noi log theo thu tu co dinh G1,G2,G3 vao `LogGop` + MOT dong `INTEGRATION SHARD: ...`.
    `Tep`/`ThamSoCoSo` tham so hoa de test dung tien trinh GIA (khong chay bo integration that).
    Tra { Ok; Loi[]; DongIn[]; Shards[]; Tong }.
#>
function Chay-IntegrationShard {
    param(
        [string]$Tep = 'dotnet',
        [Parameter(Mandatory)][string[]]$ThamSoCoSo,
        [Parameter(Mandatory)][string]$ThuMucNguon,
        [Parameter(Mandatory)][string]$ThuMucLog,
        [Parameter(Mandatory)][string]$LogGop,
        [int]$SoSongSong = 1,
        [int]$Nguong = 0
    )

    if ($Nguong -le 0) { $Nguong = Lay-NguongPassedIntegration }

    New-Item -ItemType Directory -Force -Path $ThuMucLog | Out-Null
    $dongIn = [System.Collections.Generic.List[string]]::new()

    # D-592 (a): in SO SHARD SONG SONG THUC DUNG (sau khi ap mac dinh/tham so; <1 => 1 nhu Chay-CacShard) + so nhan CPU,
    # de gate.log va integration.log ghi lai cau hinh da do (bang chung do thoi gian khong phu thuoc may).
    $dongCauHinh = ("SoShardSongSong={0} ProcessorCount={1}" -f [Math]::Max(1, $SoSongSong), [Environment]::ProcessorCount)
    $dongIn.Add($dongCauHinh)

    $bang = Lay-LopTheoCollection -ThuMucNguon $ThuMucNguon
    $lopG2 = if ($bang.Contains('loyalty-host')) { @($bang['loyalty-host']) } else { @() }
    $lopG3 = if ($bang.Contains('wp53')) { @($bang['wp53']) } else { @() }
    $loc = Tao-BoLocShard -LopG2 $lopG2 -LopG3 $lopG3

    $mota = [ordered]@{
        G1 = ("G1 = phan bu: mo moi lop tru {0} lop cua G2/G3 (filter phu dinh)" -f ($lopG2.Count + $lopG3.Count))
        G2 = ("G2 = collection loyalty-host, {0} lop: {1}" -f $lopG2.Count, ($lopG2 -join ', '))
        G3 = ("G3 = collection wp53, {0} lop: {1}" -f $lopG3.Count, ($lopG3 -join ', '))
    }
    foreach ($k in $mota.Keys) { $dongIn.Add($mota[$k]) }

    # --- dem --list-tests (N0, N1..N3) ---
    $demLog = Join-Path $ThuMucLog 'integration-list-N0.log'
    & $Tep @ThamSoCoSo '--list-tests' *> $demLog
    $n0 = Dem-SoCaListTests -DuongLog $demLog

    $nShard = @()
    foreach ($ten in (Lay-TenCacShard)) {
        $lg = Join-Path $ThuMucLog ("integration-list-{0}.log" -f $ten)
        & $Tep @ThamSoCoSo '--list-tests' '--filter' $loc[$ten] *> $lg
        $nShard += (Dem-SoCaListTests -DuongLog $lg)
    }

    $loiDem = @(Kiem-TongSoCaListTests -N0 $n0 -NShard $nShard)
    $dongIn.Add(("--list-tests: N0 = {0}; G1/G2/G3 = {1}/{2}/{3}" -f $n0, $nShard[0], $nShard[1], $nShard[2]))

    if ($loiDem.Count -gt 0) {
        $nd = $dongCauHinh + "`n" + ($mota.Values -join "`n") + "`n" + ($loiDem -join "`n") + "`n"
        [IO.File]::WriteAllText($LogGop, $nd, [Text.UTF8Encoding]::new($false))
        return [pscustomobject]@{ Ok = $false; Loi = $loiDem; DongIn = @($dongIn); Shards = @(); Tong = $null }
    }

    # --- chay shard ---
    $dinhNghia = @(Lay-TenCacShard | ForEach-Object { [pscustomobject]@{ Ten = $_; Filter = $loc[$_] } })
    $kq = @(Chay-CacShard -Shards $dinhNghia -Tep $Tep -ThamSoCoSo $ThamSoCoSo -ThuMucLog $ThuMucLog -SoSongSong $SoSongSong)
    $tong = Gop-KetQuaShard -Shards $kq -Nguong $Nguong

    # --- noi log theo thu tu co dinh ---
    $gop = [System.Text.StringBuilder]::new()
    [void]$gop.AppendLine($dongCauHinh)
    foreach ($sh in $kq) {
        [void]$gop.AppendLine(("===== SHARD {0} (exit {1}) =====" -f $sh.Ten, $sh.Ma))
        [void]$gop.AppendLine($mota[$sh.Ten])
        [void]$gop.AppendLine($sh.NoiDung)
    }
    [void]$gop.AppendLine($tong.DongTong)
    [IO.File]::WriteAllText($LogGop, $gop.ToString(), [Text.UTF8Encoding]::new($false))

    foreach ($sh in $kq) {
        $r = Doc-KetQuaShard -NoiDung $sh.NoiDung
        $dongIn.Add(("shard {0}: exit {1}, Passed {2}, Failed {3}, Skipped {4}" -f $sh.Ten, $sh.Ma, $r.Passed, $r.Failed, $r.Skipped))
    }
    $dongIn.Add($tong.DongTong)

    return [pscustomobject]@{ Ok = $tong.Ok; Loi = @($tong.Loi); DongIn = @($dongIn); Shards = $kq; Tong = $tong }
}
