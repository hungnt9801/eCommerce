<#
.SYNOPSIS
    🚨 CHAY TAT CA PHEP KIEM bang MOT lenh — va THAT BAI NGAY khi mot buoc hong.

.DESCRIPTION
    ══════════════════════════════════════════════════════════════════════════════════════════════
    🔑 VI SAO SCRIPT NAY TON TAI:

    Truoc no, **moi vong lam viec** phai chay **nam buoc bang tay**: build · unit test · integration
    test · mermaid · (va kiem moc DLL). ⚠️ Va moi buoc deu co **bay rieng** da can nguoi:

      • **`dotnet build ... | Select-String`** ⇒ 🔒 **CHE MAT exit code** (`$LASTEXITCODE` khi do la cua
        `Select-String`, **luon 0**) ⇒ *"build 0 loi"* co the la **SAI** (bai hoc `web-001` §97.6);
      • **`dotnet build` `exit 0` ma binary KHONG DOI** (tien trinh dang giu tep) ⇒ 🔒 test do vi **LY DO SAI**
        ⇒ ket luan sai ve **SAN PHAM** (bai hoc §97.6 · §98.6 · `sal-006` §21.6 · §22.7 — **BON LAN**);
      • **quen mot buoc** ⇒ 📌 *"tat ca xanh"* nhung thuc ra **chua chay** buoc do — va **khong ai** biet.

    ✅ Script nay gom lai: **mot lenh, nhieu buoc, exit code that, dung ngay khi hong.**
    📌 Va no la **nen cua CI**: khi nao them CI thi chi can goi script nay.

    🆕 **`N10` (`WP-09`) — CONG CO THEM 3 BUOC FE** (truoc do chi kiem .NET ⇒ *nua san pham* trong
    `apps/admin-web` khong co luoi an toan nao):
      • **typecheck + unit test (Vitest)** — ham thuan: dinh dang `vi-VN`, BOM/`;` cua CSV, cong thuc tien POS;
      • **`gen:api` khong lam doi `schema.d.ts`** — hop dong OpenAPI bi sua tay / quen commit;
      • *(chi voi `-DayDu`)* **Playwright 8 luong** — `tools/e2e.ps1`.
    📌 Nua **nang** cua drift (controller → `openapi.v1.json`, can Host dang chay) o `tools/kiem-openapi-drift.ps1`
    + job CI `openapi-drift`; dat o day se bien cong 40s thanh 3 phut moi lan chay.

    🆕 **`U45-4` (`WP-45`, `D-361`/`D-414`) — CONG NGAN SACH BUNDLE + HIEU NANG:**
      • **mac dinh:** `tools/kiem-ngan-sach-bundle.ps1` — `< 200 KB gzip/trang danh sach` (baseline dong bang
        co `D-xx`; Linux fail-closed, Windows in `BO QUA DO` + exit 0 vi `D-335`);
      • **`-DayDu` va CHI Linux:** `tools/kiem-hieu-nang-datatable.ps1` — `BR-08` **median <= 16,7 ms VA max <= 25 ms**,
        moi story **3 luot doc lap**, story DAT khi **>= 2/3 luot dat** (`D-414`/`D-415`; p95 chi de theo doi, khong chan).

    ══════════════════════════════════════════════════════════════════════════════════════════════════
    🔒 **HAI QUY TAC DO CHINH SCRIPT NAY THI HANH (khong phai loi khuyen):**

    **① KHONG BAO GIO ong danh output cua lenh ma ta can exit code.** Moi lenh ghi ra **tep tam**, roi
    doc tep do ⇒ ✅ `$LASTEXITCODE` luon la cua **chinh lenh**.

    **② BUILD XONG PHAI KIEM MOC NHI PHAN** (`tools\kiem-moc-build.ps1`) ⇒ 🚨 `exit 1` nghia la
    **ban build KHONG VAO** ⇒ 🔒 **DUNG** lai ngay, **khong** chay test (test tren binary cu se do vi
    **LY DO SAI** va lam nguoi sua **ket luan sai ve san pham**).

.PARAMETER BoQuaIntegration
    Bo qua buoc integration test (📌 dung khi can vong lap nhanh; ⚠️ **KHONG** dung truoc khi commit).

.PARAMETER BoQuaE2E
    Bo qua buoc probe co phien (`web-001` §97). 📌 Mac dinh **cung** bo qua khi khong co `-DayDu`
    vi buoc nay **khoi dong Web** (cham, va can cong 5100 trong).

.PARAMETER DayDu
    Chay **ca** buoc E2E: `kiem-e2e.ps1` (HTML that cua Razor) **va** `tools/e2e.ps1` (Playwright 8 luong Web
    Admin — `WP-09`). ⚠️ Cham hon nhieu (phai bat Host + Next).

.EXAMPLE
    # Vong lap nhanh trong luc sua
    pwsh -File tools\kiem-tat-ca.ps1 -BoQuaIntegration

    # Truoc khi commit (mac dinh: build + moc + unit + integration + mermaid)
    pwsh -File tools\kiem-tat-ca.ps1

    # Day du (them E2E co phien)
    pwsh -File tools\kiem-tat-ca.ps1 -DayDu
#>
[CmdletBinding()]
param(
    [switch]$BoQuaIntegration,
    [switch]$BoQuaE2E,
    [switch]$DayDu
)

$ErrorActionPreference = 'Stop'

# 🔑 Thu vien "mot cho" cho moi thu khac nhau giua Windows va Linux (`XC-007` P-01/P-02, `S9` 21/10/2026).
#    ⚠️ Chi co HAM ⇒ nap an toan (khong co `param` cap tep de ghi de tham so cua script nay).
. (Join-Path $PSScriptRoot 'nen-tang.ps1')

$goc = Split-Path -Parent $PSScriptRoot
$thuMucTam = Join-Path $goc 'tools\_tam-kiem'
New-Item -ItemType Directory -Force -Path $thuMucTam | Out-Null

$ketQua = [System.Collections.Generic.List[object]]::new()
$dongHo = [System.Diagnostics.Stopwatch]::StartNew()

function Buoc {
    param([string]$Ten, [scriptblock]$Than)

    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    Write-Output ""
    Write-Output ("── [{0}] {1}" -f ($ketQua.Count + 1), $Ten)
    Write-Output ("   {0}" -f ('─' * 70))

    & $Than

    $sw.Stop()
    $ketQua.Add([pscustomobject]@{ Ten = $Ten; Giay = [Math]::Round($sw.Elapsed.TotalSeconds, 1) })
    Write-Output ("   ✅ XONG ({0}s)" -f [Math]::Round($sw.Elapsed.TotalSeconds, 1))
}

<#
    🔒 **HAM CHAY LENH KHONG ONG DANH** — tra ve `exit code` THAT.
    📌 `[ref]` cho output vi PowerShell khong cho tra hai gia tri bang mot `return`.
#>
function ChayLenh {
    param([string]$Tep, [string[]]$ThamSo, [string]$TenTepLog)

    $duongLog = Join-Path $thuMucTam $TenTepLog

    # ⚠️ `*>` (khong phai `|`) ghi TAT CA luong ra tep ⇒ khong co ong danh nao che exit code.
    & $Tep @ThamSo *> $duongLog
    $ma = $LASTEXITCODE

    return [pscustomobject]@{ Ma = $ma; Log = $duongLog }
}

# ── BUOC 0: DON TIEN TRINH CU (chong bay "binary khong doi") ────────────────────────────────
Buoc 'Don tien trinh eCommerce cu + cho cong TRONG' {
    # 🚨 PHAI lam TRUOC khi build: mot tien trinh dang chay **giu tep** ⇒ build ghi hut ma van `exit 0`.
    # 📌 Day chinh la nguyen nhan cua **BON LAN** tra gia (xem `.DESCRIPTION`).
    #
    # 🚨 **`XC-007` P-01/P-02 — DO LA KHONG DUOC PHA THUOC HE DIEU HANH** (`S9`, 21/10/2026):
    #    ban cu dung `Get-CimInstance Win32_Process` + `Get-NetTCPConnection`. Ca hai **chi co tren Windows**;
    #    tren Linux chung **im lang tra rong** ⇒ 🔑 buoc nay bao *"0 tien trinh, cong TRONG"* trong khi su that
    #    nguoc lai ⇒ bay "build ghi hut" quay lai, va te hon la **cong bao XANH** cho mot phep kiem khong chay.
    #    ✅ Nay dung `tools/nen-tang.ps1` (thuan .NET + `ps`/`ss`) — cung mot phep do, hai he dieu hanh.
    $cacPid = @(Lay-TienTrinhECommerce)

    Write-Output ("   Tim thay {0} tien trinh eCommerce dang chay." -f $cacPid.Count)

    foreach ($p in $cacPid) {
        Stop-Process -Id $p -Force -ErrorAction SilentlyContinue
    }

    if ($cacPid.Count -gt 0) {
        Write-Output "   Da dung. Cho cong 5000/5100 TRONG..."
        $hetHan = (Get-Date).AddSeconds(60)

        while ((Get-Date) -lt $hetHan) {
            $biChiem = @()
            foreach ($cong in @(5000, 5100)) {
                if (Test-CongDangMo -Cong $cong) { $biChiem += $cong }
            }

            if ($biChiem.Count -eq 0) { break }
            Start-Sleep -Milliseconds 500
        }
    }

    foreach ($c in @(5000, 5100)) {
        if (Test-CongDangMo -Cong $c) {
            Write-Output ("   🚨 CONG {0} VAN BI CHIEM ⇒ build se ghi hut (binary khong doi)." -f $c)

            # 📌 Tren Linux co the **khong doc duoc PID** (`ss -ltnp` can quyen cua tien trinh do) ⇒ neu
            #    khong noi ro thi nguoi doc log se tuong *"khong co tien trinh nao"* trong khi cong **van bi chiem**.
            $pidChiem = @(Lay-PidDangNghe -Cong $c)
            if ($pidChiem.Count -eq 0) {
                Write-Output "      (khong doc duoc PID dang giu cong — tren Linux can quyen cua tien trinh do)"
            }
            else {
                Write-Output ("      PID dang giu cong: {0}" -f ($pidChiem -join ', '))
            }

            throw "Cong $c bi chiem."
        }
    }

    Write-Output "   ✅ Cong 5000/5100 TRONG, khong con tien trinh eCommerce."
}

# ── BUOC 1: GHI NHO MOC + BUILD + KIEM MOC ─────────────────────────────────────────────────
Buoc 'Build (va KIEM MOC nhi phan)' {
    # ① Ghi nho moc TRUOC khi build — 🔑 bat buoc, neu khong thi buoc kiem moc la VO NGHIA.
    $g = ChayLenh 'pwsh' @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'kiem-moc-build.ps1'),
        '-GhiNho', '-Ten', 'eCommerce.*.dll') 'moc-ghi.log'

    if ($g.Ma -ne 0) {
        Get-Content $g.Log | Select-Object -Last 5 | ForEach-Object { "   $_" }

        # 🚨 `XC-007` **F2** / P-04 (do lai o `S9` 21/10/2026): `exit 2` tu buoc GHI NHO nghia la
        # **MOI TRUONG**, khong phai ma nguon — tren runner **SACH** thuc ra chua co `bin/` nao de ghi moc.
        # 📌 Tach thong diep nay ra vi neu gop chung, nguoi doc log se **di sua ma nguon** trong khi viec can
        # lam la **build lam nong truoc** (hoac sua duong dan `-ThuMuc` — P-04).
        if ($g.Ma -eq 2) {
            throw ("GHI NHO MOC VO NGHIA (exit 2) ⇒ MOI TRUONG, khong phai ma nguon: chua co thu muc output nao " +
                "(runner sach?) — hoac duong dan -ThuMuc sai (P-04). 🔒 CI phai BUILD LAM NONG truoc khi goi cong.")
        }

        throw "Ghi nho moc THAT BAI (exit $($g.Ma))."
    }

    # ② Build. ⚠️ `--no-incremental` + `/nodeReuse:false` de khong co cache nao che viec ghi hut.
    $b = ChayLenh 'dotnet' @('build', (Join-Path $goc 'eCommerce.slnx'), '-v', 'm', '--no-incremental',
        '/nodeReuse:false') 'build.log'

    $soLoi = @(Select-String -Path $b.Log -Pattern ': error ' -SimpleMatch -ErrorAction SilentlyContinue).Count
    Write-Output ("   dotnet build exit={0} · so dong loi={1}" -f $b.Ma, $soLoi)

    if ($b.Ma -ne 0 -or $soLoi -gt 0) {
        # 🔑 In **dong loi** ra (khong chi so dem) — neu khong thi nguoi doc phai mo tep log.
        Select-String -Path $b.Log -Pattern ': error ' -SimpleMatch |
            Select-Object -Unique -First 10 | ForEach-Object { "   $($_.Line.Trim())" }
        throw "BUILD HONG (exit $($b.Ma), $soLoi dong loi)."
    }

    # ③ 🚨 KIEM MOC — `exit 1` nghia la **ban build KHONG VAO**.
    $k = ChayLenh 'pwsh' @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'kiem-moc-build.ps1'),
        '-Kiem', '-Ten', 'eCommerce.*.dll') 'moc-kiem.log'

    Get-Content $k.Log | Where-Object { $_ -match 'KIEM MOC|✅|🚨|KHONG DOI' } |
        Select-Object -First 6 | ForEach-Object { "   $_" }

    if ($k.Ma -eq 1) {
        # 🔒 **DUNG NGAY, KHONG chay test.** Test tren binary cu se do vi **LY DO SAI** ⇒ nguoi sua
        # **ket luan sai ve san pham** — dung bay da can **BON LAN**.
        Get-Content $k.Log | Select-Object -Last 12 | ForEach-Object { "   $_" }
        throw "BAN BUILD KHONG VAO (moc nhi phan khong doi). DUNG: khong chay test tren binary cu."
    }

    if ($k.Ma -ne 0) {
        Get-Content $k.Log | Select-Object -Last 5 | ForEach-Object { "   $_" }
        throw "Phep kiem moc VO NGHIA (exit $($k.Ma)) — kiem lai loc tep."
    }

    Write-Output "   ✅ Build DA VAO (moi moc deu doi)."
}

# ── BUOC 2: UNIT TEST ──────────────────────────────────────────────────────────────────────
Buoc 'Unit test (eCommerce.Tests)' {
    $t = ChayLenh 'dotnet' @('test', (Join-Path $goc 'test\eCommerce.Tests\eCommerce.Tests.csproj'),
        '--nologo', '--no-build') 'unit.log'

    $dong = Select-String -Path $t.Log -Pattern 'Passed!|Failed!' | Select-Object -First 1
    if ($dong) { Write-Output ("   {0}" -f $dong.Line.Trim()) }

    if ($t.Ma -ne 0) {
        Select-String -Path $t.Log -Pattern 'Failed |Error Message' -Context 0,3 |
            Select-Object -First 8 | ForEach-Object { "   $($_.Line.Trim())" }
        throw "UNIT TEST DO (exit $($t.Ma))."
    }
}

# ── BUOC 3: INTEGRATION TEST ───────────────────────────────────────────────────────────────
if (-not $BoQuaIntegration) {
    Buoc 'Integration test (eCommerce.IntegrationTests)' {
        $t = ChayLenh 'dotnet' @('test', (Join-Path $goc 'test\eCommerce.IntegrationTests\eCommerce.IntegrationTests.csproj'),
            '--nologo') 'integration.log'

        $dong = Select-String -Path $t.Log -Pattern 'Passed!|Failed!' | Select-Object -First 1
        if ($dong) { Write-Output ("   {0}" -f $dong.Line.Trim()) }

        if ($t.Ma -ne 0) {
            # 📌 Integration test dung **Testcontainers** ⇒ neu Docker khong chay thi loi o DAY, va phai
            # **noi ro** vi do la **moi truong**, khong phai **ma nguon**.
            Select-String -Path $t.Log -Pattern 'Failed |Error Message|Docker|container' -Context 0,2 |
                Select-Object -First 6 | ForEach-Object { "   $($_.Line.Trim())" }
            throw "INTEGRATION TEST DO (exit $($t.Ma)) — kiem Docker/Testcontainers truoc khi ket luan ve ma nguon."
        }
    }
}
else {
    Write-Output ""
    Write-Output '── [BO QUA] Integration test (theo -BoQuaIntegration)'
}

# ── BUOC 4: MERMAID ────────────────────────────────────────────────────────────────────────
Buoc 'Tai lieu: kiem khoi mermaid' {
    Push-Location (Join-Path $goc 'tools')
    try {
        $m = ChayLenh 'npm' @('run', 'check:mermaid') 'mermaid.log'
    }
    finally {
        Pop-Location
    }

    Get-Content $m.Log | Select-Object -Last 2 | ForEach-Object { "   $_" }

    if ($m.Ma -ne 0) { throw "KIEM MERMAID DO (exit $($m.Ma))." }
}

# ── BUOC 4a: CONG TAI LIEU — WP dang code phai co tai lieu DAT (`D-211`, `D-212` (ii)) ──────
Buoc 'Cong tai lieu: WP dang code co duyet khong' {
    # 🚨 VI SAO CO BUOC NAY (`D-209` ⑥, `D-211` ①): "ma nao *chua* ma co WP dang code ⇒ DO" la mot
    #    **DoD** cua `D-209` nhung chua co cong may. 📌 Chi chay che do `Code` — `MergeMain` (doi chu ky
    #    **NGUOI**) nam o `.github/workflows/cong-tai-lieu.yml` tren `pull_request` base `main`
    #    (`D-212` (ii)); nhet `MergeMain` vao day se chan ca `push`/`schedule` va lam cong cuc bo DO
    #    cho moi WP co ma (dung y cho CI, sai cho vong lap phat trien).
    $c = ChayLenh 'pwsh' @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'probe-cong-tai-lieu.ps1'),
        '-CheDo', 'Code') 'cong-tai-lieu.log'

    # 📌 In **ly do** (WP nao, ma nao, ket qua) — khong chi mot dong "XANH" suong.
    Get-Content $c.Log | Select-Object -Last 4 | ForEach-Object { "   $_" }

    # 🔒 `exit 2` = KHONG XAC DINH DUOC (khong suy duoc WP / khong anh xa duoc ma) ⇒ **DO** (fail-closed).
    #    📌 Khong duoc coi ma 2 la "khong ap dung": do la che do ma `D-212` (i) cam coi la xanh.
    if ($c.Ma -eq 2) {
        Get-Content $c.Log | Select-Object -Last 10 | ForEach-Object { "   $_" }
        throw 'CONG TAI LIEU KHONG XAC DINH DUOC (exit 2, fail-closed) — khong suy duoc WP hoac khong anh xa duoc ma tai lieu; nguoi phai xem.'
    }

    if ($c.Ma -ne 0) {
        Get-Content $c.Log | Select-Object -Last 20 | ForEach-Object { "   $_" }
        throw "CONG TAI LIEU DO (exit $($c.Ma)) — WP dang code co tai lieu CHUA dat; xem log: $($c.Log)"
    }
}

# ── BUOC 4b: FE — TYPECHECK + UNIT TEST (`WP-09`) ─────────────────────────────────────────
Buoc 'FE: typecheck + unit test (Vitest)' {
    # 🔑 **VI SAO BUOC NAY O DAY (khong phai "chay rieng khi nho"):** `apps/admin-web` la mot nua san pham.
    # Truoc `N10`, cong chi kiem .NET ⇒ FE sai type hoac hong ham thuan (dinh dang `vi-VN`, BOM CSV, cong
    # thuc tien POS) **khong** lam cong do. 📌 *"Cong khong chay tu dong thi khong phai cong"* (`XC-007`).
    Push-Location (Join-Path $goc 'apps\admin-web')
    try {
        $tc = ChayLenh 'pnpm' @('run', 'typecheck') 'fe-typecheck.log'
        if ($tc.Ma -ne 0) {
            Get-Content $tc.Log | Select-Object -Last 8 | ForEach-Object { "   $_" }
            throw "TYPECHECK FE DO (exit $($tc.Ma)) — xem $($tc.Log)"
        }
        Write-Output '   ✅ typecheck FE (tsc --noEmit): 0 loi.'

        $ut = ChayLenh 'pnpm' @('run', 'test') 'fe-unit.log'
        $tong = Select-String -Path $ut.Log -Pattern 'Tests\s+\d+ passed|Tests\s+\d+ failed' |
            Select-Object -First 1

        if ($tong) { Write-Output ("   {0}" -f $tong.Line.Trim()) }

        if ($ut.Ma -ne 0) {
            Select-String -Path $ut.Log -Pattern 'FAIL|AssertionError|Error' | Select-Object -First 10 |
                ForEach-Object { "   $($_.Line.Trim())" }
            throw "UNIT TEST FE DO (exit $($ut.Ma)) — xem $($ut.Log)"
        }
    }
    finally {
        Pop-Location
    }
}

# ── BUOC 4b-2: FE — LINT (`D-327`, `U41-2`) ─────────────────────────────────────────────────
Buoc 'FE: lint (pnpm lint)' {
    # 🔑 **VI SAO CO BUOC NAY (`D-327`, `U41-2` — chuoi `ui-1`):** tu `U41-2`, repo co **mot** cong lint
    # goc: `pnpm lint` = `pnpm -r --if-present lint`, phu **ca** `apps/admin-web` (`eslint .`) lan
    # `packages/ui` (`eslint src --max-warnings=0`). 📌 Truoc do typecheck **khong** bat duoc rule
    # `jsx-a11y` / `react-hooks` / thu tu import ⇒ mot rule moi co the **bi tat** ma cong van xanh.
    # 🔒 Chay o **GOC repo** (khong phai trong `apps/admin-web`) de `-r` quet **moi** goi workspace.
    Push-Location $goc
    try {
        $l = ChayLenh 'pnpm' @('run', 'lint') 'fe-lint.log'
    }
    finally {
        Pop-Location
    }

    # 📌 In **dong tong ket** (error/warning) neu bat duoc — de nguoi doc thay con so THAT, khong "OK" suong.
    $tong = Select-String -Path $l.Log -Pattern '\d+ problems? \(' | Select-Object -First 1
    if ($tong) { Write-Output ("   {0}" -f $tong.Line.Trim()) }

    if ($l.Ma -ne 0) {
        Select-String -Path $l.Log -Pattern 'error|warning|problem' | Select-Object -First 12 |
            ForEach-Object { "   $($_.Line.Trim())" }
        throw "LINT FE DO (exit $($l.Ma)) — xem $($l.Log)"
    }
}

# ── BUOC 4b-3: FE — TUONG PHAN TOKEN (`WP-42`, `D-344`; chuoi `ui-1`) ─────────────────────
Buoc 'FE: tuong phan token (check-contrast)' {
    # 🔑 **VI SAO CO BUOC NAY (`WP-42`, `D-344` — chuoi `ui-1`):** token la hop dong cua CA HAI theme.
    #    Mot cap mau trat AA (chu < 4.5:1) la loi nguoi dung NHIN THAY, nhung axe tren route sang **khong**
    #    bat duoc theme toi (app luon phat `data-theme="light"`, `DARK_THEME_ENABLED=false` — BR-17).
    #    ⇒ `check-contrast.mjs` tinh WCAG cho **28 cap toi** thang tu `tokens.css`/`theme.css`.
    #    📌 DoD `U2` cua `.claude/skills/ui-pipeline/SKILL.md` §2 liet ke phep kiem nay canh lint/typecheck.
    # 🔒 `exit 0` khi theme toi dat **28/28 cap AA**.
    # ⚠️ **5 WARN cua theme SANG (E1-E5) la NO DA BIET `D-344` Q1 — KHONG lam do cong, va script van `exit 0`.**
    #    📌 Dung "sua" bang cach doi WARN thanh loi: no lam do moi lan chay ma khong them thong tin gi (noi
    #    dung no da ghi o testplan/a11y). Cho `ds` tra het no o hang sau (`U44-n`).
    # 🔒 `node` khong co tren PATH ⇒ `ChayLenh` tra ma loi va `throw` ngay (fail-closed) — KHONG bo qua.
    Push-Location $goc
    try {
        $c = ChayLenh 'node' @('packages/ui/scripts/check-contrast.mjs') 'fe-contrast.log'
    }
    finally {
        Pop-Location
    }

    # 📌 In dong tong ket (`AA: 28/28`) + cac WARN cua theme sang — de nguoi doc thay con so THAT, khong "OK" suong.
    Get-Content $c.Log | Select-String -Pattern 'WARN|AA: \d+/\d+' | ForEach-Object { "   $($_.Line.Trim())" }

    if ($c.Ma -ne 0) {
        Get-Content $c.Log | Select-String -Pattern 'FAIL|Error|thieu' | Select-Object -First 12 |
            ForEach-Object { "   $($_.Line.Trim())" }
        throw "TUONG PHAN TOKEN DO (exit $($c.Ma)) — xem $($c.Log)"
    }
}

# ── BUOC 4b-4: FE — BUILD STORYBOOK (`WP-42`, `D-329`; chuoi `ui-1`) ──────────────────────
Buoc 'FE: build Storybook (build-storybook)' {
    # 🔑 **VI SAO CO BUOC NAY (`WP-42`, `D-329`/`D-345`):** Storybook la noi **DUY NHAT** chung minh token o
    #    theme toi + mat do compact (app khong render toi duoc toi `WP-51` — BR-17). 📌 `storybook build` la
    #    phep kiem bien dich story + addon: no do khi story thieu import, config vite sai, hay addon a11y/
    #    themes bi go — va `U42-3` dua tren `storybook-static/` de so anh story (10/10 x2).
    # 📌 Dau ra `packages/ui/storybook-static/` da nam trong `packages/ui/.gitignore` (dong 2) ⇒ khong lam ban
    #    `git status`; neu bi commit nham thi do la artefact build, xoa duoc.
    Push-Location $goc
    try {
        $s = ChayLenh 'pnpm' @('--filter', '@ecommerce/ui', 'build-storybook') 'fe-storybook.log'
    }
    finally {
        Pop-Location
    }

    Get-Content $s.Log | Select-String -Pattern 'built in|Output directory|error' | Select-Object -First 6 |
        ForEach-Object { "   $($_.Line.Trim())" }

    if ($s.Ma -ne 0) {
        Get-Content $s.Log | Select-Object -Last 12 | ForEach-Object { "   $_" }
        throw "BUILD STORYBOOK DO (exit $($s.Ma)) — xem $($s.Log)"
    }
}

# ── BUOC 4b-5: FE — KHOA i18n `vi` = `en` (`WP-43`, `D-347`; chuoi `ui-1`) ─────────────────
Buoc 'FE: i18n keys (check:i18n)' {
    # 🔑 **VI SAO CO BUOC NAY (`WP-43`, `D-347` — chuoi `ui-1`):** mot khoa thieu trong `en.json` la MOT CHU
    #    CHUA DICH ma nguoi dung **NHIN THAY**; mot khoa chi co o `en` ma thieu o `vi` la **duong lui hong**
    #    (`vi` la ban goc — `D-347`). 📌 `BR-03`/`BR-04`/`BR-10` cua `docs/ui/03-i18n.md` doi tap khoa
    #    `vi` == `en` (khac biet = 0), khoa ASCII dung 6 namespace; DoD `ui-pipeline` §2 ghi *"kiem thieu
    #    khoa i18n exit 0 (tu `WP-43`)"* ⇒ phai nam trong **cong MAC DINH** (khong chi `-DayDu`).
    # 🔒 Vi sao `fe-lint`/typecheck KHONG bat duoc: `vi.json` va `en.json` la HAI tep doc lap — `eslint`/`tsc`
    #    khong doi chieu tap khoa giua chung. `check-i18n.mjs` lam dung viec do (thuan Node, 0 phu thuoc).
    # 📌 `exit 0` khi `vi 78 keys = en 78 keys`; `exit 1` khi lech (in danh sach khoa thieu).
    # 🔒 `node`/`pnpm` khong co tren PATH ⇒ `ChayLenh` tra ma loi va `throw` ngay (fail-closed) — KHONG bo qua.
    Push-Location $goc
    try {
        $c = ChayLenh 'pnpm' @('--filter', '@ecommerce/admin-web', 'run', 'check:i18n') 'fe-i18n.log'
    }
    finally {
        Pop-Location
    }

    # 📌 In dong tong ket (`vi 78 keys = en 78 keys`) neu bat duoc — de nguoi doc thay con so THAT, khong "OK" suong.
    Get-Content $c.Log | Select-String -Pattern 'check:i18n OK|check:i18n FAILED' |
        ForEach-Object { "   $($_.Line.Trim())" }

    if ($c.Ma -ne 0) {
        Get-Content $c.Log | Select-Object -Last 12 | ForEach-Object { "   $_" }
        throw "CHECK i18n DO (exit $($c.Ma)) — xem $($c.Log)"
    }
}

# ── BUOC 4b-6: FE — NGAN SACH BUNDLE TRANG DANH SACH (`D-361`; chuoi `ui-1`) ──────────────
Buoc 'FE: ngan sach bundle trang danh sach (< 200 KB gzip — D-361)' {
    # 🔑 **VI SAO CO BUOC NAY (`D-361`, WP-45/U45-4):** `< 200 KB gzip/trang danh sach` la
    #    `BR-29`/`01` §8. Cong `tools/kiem-ngan-sach-bundle.ps1` do `ops` tao o `U45-4`:
    #    do gzip muc 9 cua "First Load JS" tung route (app-build-manifest + build-manifest),
    #    doi chieu baseline DONG BANG co `D-xx` (`tools/ngan-sach-bundle-baseline.ps1`).
    # 📌 CI Linux (`ci.yml`) chay `pnpm build` NGAY TRUOC `-DayDu` => `.next` moi; Linux
    #    fail-closed (`.next` thieu/cu => exit 2). Windows (`D-335` EPERM `.next/standalone`)
    #    => script in `BO QUA DO` + exit 0 (buoc VAN hoan tat, ci-khang-dinh A5 khong lech).
    $b = ChayLenh 'pwsh' @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'kiem-ngan-sach-bundle.ps1')) 'fe-bundle.log'

    # 📌 In bang so do (B + KiB + KB(1000)) — de nguoi doc thay con so THAT, khong "OK" suong.
    Get-Content $b.Log | Select-Object -Last 24 | ForEach-Object { "   $_" }

    if ($b.Ma -ne 0) {
        throw "NGAN SACH BUNDLE DO (exit $($b.Ma)) — xem $($b.Log)"
    }
}

# ── BUOC 4c: FE — HOP DONG OPENAPI KHONG LECH (`WP-09`) ────────────────────────────────────
Buoc 'FE: gen:api khong lam doi schema.d.ts (hop dong OpenAPI)' {
    # 🚨 **VI SAO LA "SINH LAI ROI SO", KHONG PHAI `git diff`:** working tree co the dang co thay doi hop le
    # **chua commit** ⇒ so voi `HEAD` se bao "lech" vo nghia. O day: sinh lai tu **snapshot da commit** roi so
    # **truoc/sau** ⇒ chi bao khi `schema.d.ts` **khong khop** voi `openapi.v1.json`.
    # 📌 Day la nua **re** cua cong drift (khong can Host). Nua **nang** (controller → snapshot can Host dang
    # chay) nam o `tools/kiem-openapi-drift.ps1` + job CI `openapi-drift`.
    $schema = Join-Path $goc 'packages\api-client\src\schema.d.ts'

    if (-not (Test-Path $schema)) { throw "Thieu $schema — chay 'pnpm gen:api'." }

    $truoc = (Get-FileHash -Path $schema -Algorithm SHA256).Hash

    Push-Location $goc
    try {
        $g = ChayLenh 'pnpm' @('run', 'gen:api') 'fe-gen-api.log'
    }
    finally {
        Pop-Location
    }

    $sau = (Get-FileHash -Path $schema -Algorithm SHA256).Hash

    if ($g.Ma -ne 0) {
        Get-Content $g.Log | Select-Object -Last 8 | ForEach-Object { "   $_" }
        throw "GEN API DO (exit $($g.Ma)) — xem $($g.Log)"
    }

    if ($truoc -ne $sau) {
        throw ('OPENAPI DRIFT: schema.d.ts DOI khi sinh lai tu openapi.v1.json ⇒ hop dong da bi sua tay ' +
            'hoac chua commit. Chay lai roi COMMIT schema.d.ts (do la hop dong, khong phai rac build).')
    }

    Write-Output '   ✅ schema.d.ts khop openapi.v1.json (sinh lai: KHONG doi).'
}

# ── BUOC 5: BAT BIEN DB ────────────────────────────────────────────────────────────────────
Buoc 'Bat bien DB (khong con dau vet thu nghiem)' {
    # 🔑 **BUOC NAY TON TAI VI "QUEN KIEM DB" LA BUOC DE QUEN NHAT.** Moi vong lam viec toi van kiem DB
    # **bang tay** (5-6 cau `psql`) truoc khi commit — ⚠️ va quen no thi *"tat ca xanh"* nhung **du lieu thu
    # nghiem con nam trong DB** ⇒ 📌 lan sau mot phep do se **doc phai chung** roi **ket luan sai**.
    # 🚨 **VA NO LA BUOC DUY NHAT CHAM VAO TRANG THAI THAT** (khong phai ma nguon): mermaid kiem **tai lieu**,
    # test kiem **ma**, con buoc nay kiem **cai dang nam trong database**.
    $d = ChayLenh 'pwsh' @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'kiem-db.ps1')) 'db.log'

    # 📌 In **cac dong ket qua** (co neo ✅/🚨/DB:) thay vi ca tep — 🔑 de nguoi doc thay **con so THAT**,
    # khong phai mot dong *"OK"* suong.
    Get-Content $d.Log | Where-Object { $_ -match '✅|🚨|DB:|📌' } |
        Select-Object -First 26 | ForEach-Object { "   $_" }

    if ($d.Ma -eq 2) {
        # 🔒 Ma 2 = **khong ket noi duoc / phep kiem VO NGHIA** ⇒ ⚠️ **KHONG** duoc coi la *"DB sach"*.
        # 📌 Phan biet hai ma nay la bai hoc cua `kiem-moc-build.ps1` (⚠️ `Write-Error` ep exit 1 lam **lan**
        # hai nguyen nhan **khac nhau** ⇒ nguoi doc log **khong phan biet duoc** va se **sua sai cho**).
        Get-Content $d.Log | Select-Object -Last 6 | ForEach-Object { "   $_" }
        throw 'KIEM DB VO NGHIA (khong ket noi duoc PostgreSQL?) — kiem Docker/container truoc khi ket luan.'
    }

    if ($d.Ma -ne 0) {
        Get-Content $d.Log | Select-String 'HONG' | Select-Object -First 8 | ForEach-Object { "   $($_.Line.Trim())" }
        throw "BAT BIEN DB HONG (exit $($d.Ma)) — xem log: $($d.Log)"
    }
}

# ── BUOC 6: TEST CHO CHINH CAC CONG KIEM CHUNG ─────────────────────────────────────────────
Buoc 'Test cho chinh cac cong kiem chung (khong phu thuoc MAY MAN)' {
    # 🔑 **BUOC NAY TON TAI VI HAI LOI THAT DA TIM RA NHO MAY MAN:**
    #   • `sal-006` §23.4 — `kiem-moc-build.ps1` bi **VIET NGUOC DIEU KIEN** ⇒ 🔒 **cong LUON DO**
    #     (⚠️ phat hien duoc vi toi **tinh co** chay no tren mot ban build **vua xong**);
    #   • `sal-006` §25.5 — phep tiem loi **KHONG he xay ra** (sai cu phap SQL) ⇒ 📌 suyt ket luan
    #     *"co che khong hoat dong"* (⚠️ phat hien duoc vi toi **tinh co** do lai trang thai that).
    # 🔒 **Va mot cong LUON DO thi nguoi ta hoc cach BO QUA no** ⇒ hong no = **quay lai** dung cai bay ma no
    # sinh ra de chong. ⇒ Phai co test **TU DONG**.
    #
    # 📌 **PHAM VI:** nhom ca nhanh (`kiem-moc-build.ps1`) **luon** chay — no chi cham **tep**, khong cham DB.
    # ⚠️ **Nhom ca cho `kiem-db.ps1` CHAM VAO DB THAT** (tiem roi don) ⇒ 🔑 chi chay khi buoc Integration test
    # **cung** chay: 📌 neu `-BoQuaIntegration` (vong lap nhanh) thi bo qua nhom do — ⚠️ **nhung NOI RO**.
    $thamSoTest = @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'test-cong-kiem.ps1'))

    if ($BoQuaIntegration) {
        # 🔑 `-ChiKiemMoc` = **chi** nhom khong cham DB. ⚠️ Cac ca nhom DB se **khong** duoc kiem ⇒ phai bao.
        $thamSoTest += '-ChiKiemMoc'
    }

    $t = ChayLenh 'pwsh' $thamSoTest 'test-cong.log'

    Get-Content $t.Log | Where-Object { $_ -match '✅|🚨|TEST CONG KIEM' } |
        Select-Object -First 20 | ForEach-Object { "   $_" }

    if ($t.Ma -ne 0) {
        Get-Content $t.Log | Select-String '🚨' | Select-Object -First 8 | ForEach-Object { "   $($_.Line.Trim())" }
        throw "CONG KIEM CHUNG BI HONG (exit $($t.Ma)) — xem log: $($t.Log)"
    }

    if ($BoQuaIntegration) {
        Write-Output '   ⚠️ Chi chay nhom ca KHONG cham DB (theo -BoQuaIntegration) ⇒ 🔒 DUNG commit voi ket qua nay.'
    }
}

# ── BUOC 8 (tuy chon): E2E CO PHIEN ────────────────────────────────────────────────────────
if ($DayDu -and -not $BoQuaE2E) {
    # ── BUOC 7b: HIEU NANG DataTable 60 fps (`BR-08`, `D-414`, `D-415`) — moi story 3 luot, dat >= 2/3; CHI LINUX ──
    # 🔒 Windows KHONG do (D-335 + D-414: do tren CI Linux). Dòng `── [BO QUA]` chi xuat
    #    hien tren Windows; tren CI Linux TUYET DOI khong (ci-khang-dinh A3 se do).
    if ($script:LaWindows) {
        Write-Output ''
        Write-Output '── [BO QUA] hieu nang DataTable 60fps (CI Linux — D-414/D-335)'
    }
    else {
        Buoc 'Web Admin: hieu nang DataTable 60fps (BR-08 - D-414: median+max)' {
            $h = ChayLenh 'pwsh' @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'kiem-hieu-nang-datatable.ps1')) 'fe-perf-datatable.log'

            Get-Content $h.Log | Select-Object -Last 20 | ForEach-Object { "   $_" }

            if ($h.Ma -ne 0) {
                throw "HIEU NANG DATATABLE DO (exit $($h.Ma)) — xem $($h.Log)"
            }
        }
    }

    Buoc 'E2E co phien dang nhap (web-001 §97 — HTML THAT)' {
        # 🔑 **BUOC NAY LA NO LON NHAT CON LAI — VA NO KHONG CON LA SCRIPT TAY.**
        #
        # 📌 `web-001` §97: khi toi lam **duong goi CO PHIEN**, no **ngay lap tuc** phat hien **HAI loi san pham**
        # ma **1101 unit test + 11 ca probe deu KHONG thay**:
        #   ① `MenuViewComponent` **CHUA BAO GIO render MUC CON** ⇒ nhom thanh `href="#"` — **lien ket CHET**
        #      ⇒ 🔒 nguoi dung **KHONG co loi vao** `/HanMucKenh` + `/DoiSoatThanhToan`;
        #   ② **Can cu phap ly `91/2025/QH15`** chi nam trong **chu thich Razor** ⇒ **KHONG render**.
        #
        # 🚨 **VI SAO CHUNG LOT QUA:** unit test chi soi **DU LIEU** (menu la gi), ⚠️ **khong** soi **HTML sinh ra**.
        # 🔒 **Va do la ly do buoc nay phai la THUONG TRU:** 📌 moi vong toi **phai tu viet lai** probe (hoac
        # **quen**) ⇒ 🔑 mot cong **khong chay tu dong** thi **khong phai** cong.
        $e = ChayLenh 'pwsh' @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'kiem-e2e.ps1')) 'e2e.log'

        # 📌 In **cac dong ket qua** (neo ✅/🚨/E2E:) — 🔑 de nguoi doc thay **tung ca**, khong phai mot dong *"OK"*.
        Get-Content $e.Log | Where-Object { $_ -match '✅|🚨|E2E:|Khoi menu|DON DEP' } |
            Select-Object -First 26 | ForEach-Object { "   $_" }

        if ($e.Ma -eq 0) {
            Write-Output '   ✅ HTML THAT: moi ca E2E DAT.'
        }
        else {
            Get-Content $e.Log | Select-String 'CAC CA KHONG DAT' -Context 0,8 |
                ForEach-Object { $_.Context.PostContext | ForEach-Object { "   $_" } }
            throw "E2E DO (exit $($e.Ma)) — xem log: $($e.Log). 🔒 DUNG ket luan gi ve SAN PHAM truoc khi doc tung ca."
        }
    }

    # ── BUOC 9: SỔ ĐỊA CHỈ — HTTP THẬT (ADDR-004 phần B) ────────────────────────────────────
    Buoc 'So dia chi: HTTP THAT (ADDR-004 — 2 luong cung dat mac dinh)' {
        # 🔑 **VÌ SAO PHẢI LÀ BƯỚC CỦA CỔNG (không phải probe tay):** ba câu hỏi sống còn của `ADDR-004` phần B
        # **chỉ** HTTP thật trả lời được —
        #   ① endpoint có tồn tại + đúng VERB (bài học `CUS-001` §16.2: đọc thành `POST`; và module chưa khai
        #      `ConventionalControllers` ⇒ `404` body RỖNG);
        #   ② "bỏ-trước-đặt-sau" đúng thứ tự trong MỘT transaction (PostgreSQL kiểm index **ngay từng câu lệnh**);
        #   ③ 🚨 **hai luồng cùng đặt mặc định ⇒ KHÔNG bao giờ có hai mặc định** (DoD của `S2`).
        # 📌 Một probe **tay** thì lần sau không ai chạy ⇒ đó đúng là nợ đã ghi ở `web-001` §98.7 #1.
        $p = ChayLenh 'pwsh' @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'probe-so-dia-chi.ps1')) 'diachi.log'

        Get-Content $p.Log | Where-Object { $_ -match 'DAT|KHONG DAT|PROBE SO DIA CHI|Xoa cache quyen|DON DEP' } |
            Select-Object -First 24 | ForEach-Object { "   $_" }

        if ($p.Ma -ne 0) {
            Get-Content $p.Log | Select-String 'CAC CA KHONG DAT' -Context 0,8 |
                ForEach-Object { $_.Context.PostContext | ForEach-Object { "   $_" } }
            throw "PROBE SO DIA CHI DO (exit $($p.Ma)) — xem log: $($p.Log)."
        }

        Write-Output '   ✅ HTTP THAT: moi ca so dia chi DAT.'
    }

    # ── BUOC 10: KHÁCH HÀNG — HTTP THẬT (`CUS-001`, `S3`) ─────────────────────────────────────
    Buoc 'Khach hang: HTTP THAT (CUS-001 — cong chan khach Blocked + phan trang + nhom khach)' {
        # 🔑 **VÌ SAO PHẢI LÀ BƯỚC CỦA CỔNG:** ba câu hỏi của `S3` **chỉ** HTTP thật trả lời được —
        #   ① 🚨 **khách `Blocked` có THẬT SỰ bị chặn ở đường bán hàng không** (lỗi ĐÃ XẢY RA: cổng
        #      `ChoPhepGiaoDichAsync` tồn tại mà **gọi 0 nơi** ⇒ khách bị chặn vẫn đặt được hàng). 📌 Unit test
        #      chỉ chứng minh *"lời gọi có mặt trong tệp"* — **không** chứng minh nó chạy, và **không** chứng minh
        #      *"không có tác dụng phụ"* (hàng vẫn bị giữ / sổ giá vẫn bị ghi);
        #   ② phân trang: `totalCount` phải là **tổng**, và trang 2 phải **khác** trang 1 (đếm-sau-khi-cắt là lỗi
        #      im lặng kinh điển);
        #   ③ API nhóm khách: route + verb + mã `0008` khi trùng mã (nợ `CUS-001` §16.4 #2).
        # 📌 Một probe **tay** thì lần sau không ai chạy ⇒ đúng nợ đã ghi ở `web-001` §98.7 #1.
        $p = ChayLenh 'pwsh' @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'probe-khach-hang.ps1')) 'khachhang.log'

        Get-Content $p.Log | Where-Object { $_ -match 'DAT|KHONG DAT|PROBE KHACH HANG|Xoa cache quyen|DON DEP' } |
            Select-Object -First 34 | ForEach-Object { "   $_" }

        if ($p.Ma -ne 0) {
            Get-Content $p.Log | Select-String 'CAC CA KHONG DAT' -Context 0,10 |
                ForEach-Object { $_.Context.PostContext | ForEach-Object { "   $_" } }
            throw "PROBE KHACH HANG DO (exit $($p.Ma)) — xem log: $($p.Log)."
        }

        Write-Output '   ✅ HTTP THAT: moi ca khach hang DAT.'
    }

    # ── BUOC 11: THANH TOAN — HTTP THẬT (`PAY-001` phần B, `S5`) ──────────────────────────────
    Buoc 'Thanh toan: HTTP THAT (PAY-001 — IPN trung · sai chu ky ⇒ 400 · hoan vuot ⇒ 0002)' {
        # 🔑 **VÌ SAO PHẢI LÀ BƯỚC CỦA CỔNG (không phải probe tay):** ba câu hỏi sống còn của `S5` **chỉ** HTTP
        # thật trả lời được —
        #   ① **IPN gửi trùng ⇒ chỉ ghi MỘT lần** — `TC-08` đã được chứng minh ở **hai tầng** (unit: `MarkSucceeded`
        #      trả `false`; integration: unique index `23505`) nhưng **chưa** qua **đường HTTP** — và đó là đường
        #      duy nhất cổng thật đi qua. 📌 Nếu controller trả `500`/`404`, mọi tầng dưới đúng cũng **vô nghĩa**;
        #   ② **sai chữ ký ⇒ 400 VÀ DB KHÔNG đổi** (đo **cả hai chiều**) — hàng rào chống **IPN giả**
        #      (`PAY-001` §7.7.4 #1); 📌 bỏ nó là **giao hàng miễn phí**;
        #   ③ 🚨 **vá `F-PAY-1`** (mức 🔴 Cao): IPN có **tham số RỖNG** phải được CHẤP NHẬN — bản trước **giữ**
        #      tham số rỗng ⇒ **từ chối IPN THẬT** ⇒ mất tiền im lặng. 📌 Đo được **cả hai chiều** (cách mới ⇒
        #      `200`, cách cũ ⇒ `400`).
        # 🔒 Khoá ký HMAC được đặt bằng **biến môi trường** trong probe ⇒ kiểm **chữ ký THẬT** mà **không** commit
        # bí mật nào.
        $p = ChayLenh 'pwsh' @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'probe-thanh-toan.ps1')) 'thanhtoan.log'

        Get-Content $p.Log | Where-Object { $_ -match 'DAT|KHONG DAT|PROBE THANH TOAN|DON DEP' } |
            Select-Object -First 34 | ForEach-Object { "   $_" }

        if ($p.Ma -ne 0) {
            Get-Content $p.Log | Select-String 'CAC CA KHONG DAT' -Context 0,10 |
                ForEach-Object { $_.Context.PostContext | ForEach-Object { "   $_" } }
            throw "PROBE THANH TOAN DO (exit $($p.Ma)) — xem log: $($p.Log)."
        }

        Write-Output '   ✅ HTTP THAT: moi ca thanh toan DAT.'
    }

    # ── BUOC 12: DON SAN — DUONG CHAY THAT (`SAL-005`, `S6`) ──────────────────────────────────
    Buoc 'Don san: DUONG CHAY THAT (SAL-005 — event loi ⇒ DLQ · watermark · nhat ky su kien · job D12)' {
        # 🔑 **VÌ SAO PHẢI LÀ BƯỚC CỦA CỔNG (không phải probe tay):** `sal-005` **§18.6** ghi thẳng
        # *"CHƯA ĐO ĐƯỢC RUNTIME"* và **từ chối kết luận** vì không có đường nào phát `ChannelOrderPulledEto`.
        # 📌 `S6` **làm đường gọi đó** (đúng cách §18.7 #1 đã chỉ) và biến nó thành **bước của cổng**:
        #   ① **event lỗi ⇒ DLQ, KHÔNG mất** — đến muộn + xung đột cùng mốc phải có dòng DLQ **chứa payload gốc**;
        #   ② **watermark chạy trên dữ liệu THẬT** — trước `S6` connector không trả `update_time` ⇒
        #      `AppliedSourceVersion` **luôn `null`** ⇒ luật 4 nhánh **chưa từng** chạy ở runtime;
        #   ③ 🚨 **gửi lại KHÔNG DLQ giả** — ca **đo được** một lỗi thật: hash chống trùng từng băm cả
        #      `CorrelationId` (đổi mỗi lần kéo) ⇒ mọi lần kéo lại thành "xung đột payload" ⇒ DLQ giả. 📌 Unit
        #      test **không** thấy ca này (cần **hai** lần gửi với `CorrelationId` khác nhau);
        #   ④ **job `D12` chạy XONG** — có **cả** neo mở đầu **và** kết thúc (`[D12-JOB-XONG]`); ⚠️ bài học
        #      `sal-005` §19.5 #2: *"job chết"* và *"job xong"* **trông giống hệt nhau** nếu chỉ có neo mở đầu.
        # 🔒 Không commit bí mật/khoá nào: `PocOrdersPerPull` + nhịp supervisor đặt bằng **biến môi trường**
        #    cho tiến trình Host.
        $p = ChayLenh 'pwsh' @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'probe-don-san.ps1')) 'donsan.log'

        # 🔎 `CD-D67` (`N21`): dòng **chẩn đoán** của probe đơn sàn (đếm neo log Host theo đơn) — 📌 phải lọt vào
        #    `gate.log`, không chỉ `donsan.log`, để lượt ĐỎ đọc được nguyên nhân ngay ở log của cổng.
        Get-Content $p.Log | Where-Object { $_ -match 'DAT|KHONG DAT|PROBE DON SAN|DON DEP|CD-D67' } |
            Select-Object -First 46 | ForEach-Object { "   $_" }

        if ($p.Ma -ne 0) {
            Get-Content $p.Log | Select-String 'CAC CA KHONG DAT' -Context 0,10 |
                ForEach-Object { $_.Context.PostContext | ForEach-Object { "   $_" } }
            throw "PROBE DON SAN DO (exit $($p.Ma)) — xem log: $($p.Log)."
        }

        Write-Output '   ✅ DUONG CHAY THAT: moi ca don san DAT.'
    }

    # ── BUOC 13: OVERSELL — HAI REQUEST DONG THOI (GD1 #2) ─────────────────────────────────────
    Buoc 'Oversell: HAI request DONG THOI (GD1 #2 — khong ban vuot ton)' {
        # 🔑 **VÌ SAO BƯỚC NÀY TỒN TẠI:** cổng nghiệm thu GĐ1 #2 nói *"bán vượt tồn kho là không thể —
        # có test **2 request đồng thời, 2 instance**"*. 📌 Trước 24/10/2026 **không có** phép đo nào
        # (`grep Task.WhenAll|Parallel.|Start-Job` trong `test/`+`tools/` = **0**) ⇒ tuyên bố đó chỉ là
        # **niềm tin**. `probe-oversell.ps1` bắn **hai** `POST tinh-va-giu-cho` **cùng lúc** trên SKU
        # `OnHand = 1` và đọc DB: 🔒 đúng **MỘT** lượt giữ chỗ, `Reserved <= OnHand`, `Available = 0`.
        # ⚠️ Chạy **sau** bước ⑫ để không tranh cổng 5000 với probe đơn sàn (mỗi probe tự bật/tắt Host).
        $p = ChayLenh 'pwsh' @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'probe-oversell.ps1')) 'oversell.log'

        Get-Content $p.Log | Where-Object { $_ -match 'DAT|HONG|PROBE OVERSELL' } |
            Select-Object -First 20 | ForEach-Object { "   $_" }

        if ($p.Ma -ne 0) {
            Get-Content $p.Log | Select-String 'HONG|NGOAI LE' -Context 0,3 |
                ForEach-Object { $_.Context.PostContext | ForEach-Object { "   $_" } }
            throw "PROBE OVERSELL DO (exit $($p.Ma)) — xem log: $($p.Log)."
        }

        Write-Output '   ✅ CHONG OVERSELL: hai request dong thoi ⇒ chi MOT giu duoc cho.'
    }

    # ── BUOC 14: OUTBOX — "process chet ⇒ event con ⇒ restart phat lai" ─────────────────────────
    Buoc 'Outbox: process CHET sau commit ⇒ event CON ⇒ restart PHAT LAI (GD1 #5)' {
        # 📌 Bằng chứng cho cổng #5 (*"không mất event"*): bảng outbox **có** chưa đủ — phải đo đúng kịch bản
        # commit rồi process chết. Probe tạm đặt nhịp relay **600 s** (núm `AbpEventBusBoxes:PeriodSeconds`),
        # tạo event, giết Host, khẳng định row **còn**, rồi restart nhịp 2 s và khẳng định row **biến mất**
        # + `AbpEventInbox` tăng. ⚠️ Chạy sau ⑬ để không tranh cổng 5000.
        $p = ChayLenh 'pwsh' @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'probe-outbox.ps1')) 'outbox.log'

        Get-Content $p.Log | Where-Object { $_ -match 'DAT|HONG|PROBE OUTBOX' } |
            Select-Object -First 20 | ForEach-Object { "   $_" }

        if ($p.Ma -ne 0) {
            Get-Content $p.Log | Select-String 'HONG|NGOAI LE' -Context 0,3 |
                ForEach-Object { $_.Context.PostContext | ForEach-Object { "   $_" } }
            throw "PROBE OUTBOX DO (exit $($p.Ma)) — xem log: $($p.Log)."
        }

        Write-Output '   ✅ KHONG MAT EVENT: process chet sau commit ⇒ event con ⇒ restart phat lai.'
    }

    # ── BUOC 15: OUTBOX 2 INSTANCE — hai Host cùng DB/Redis, cùng relay ────────────────────────
    Buoc 'Outbox 2 INSTANCE: hai Host cung relay ⇒ mot event, mot dong inbox' {
        # 📌 Nợ cuối của P0 #3. Hai Host (5000 + 5001) cùng DB + Redis; tạo event bằng relay 600 s,
        # rồi bật **cả hai** relay 2 s. Khẳng định: outbox dọn + event có **đúng một** dòng inbox.
        # ⚠️ Giới hạn: "một dòng inbox" chứng minh hai relay **phối hợp**, không chứng minh handler
        # chạy một lần nếu handler không ghi inbox — xem đầu tệp probe.
        $p = ChayLenh 'pwsh' @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'probe-outbox-2instance.ps1')) 'outbox2.log'

        Get-Content $p.Log | Where-Object { $_ -match 'DAT|HONG|PROBE OUTBOX 2' } |
            Select-Object -First 20 | ForEach-Object { "   $_" }

        if ($p.Ma -ne 0) {
            Get-Content $p.Log | Select-String 'HONG|NGOAI LE' -Context 0,3 |
                ForEach-Object { $_.Context.PostContext | ForEach-Object { "   $_" } }
            throw "PROBE OUTBOX 2 INSTANCE DO (exit $($p.Ma)) — xem log: $($p.Log)."
        }

        Write-Output '   ✅ HAI INSTANCE PHOI HOP: outbox don, mot event ⇒ mot dong inbox.'
    }

    # ── BUOC 16: GIU CHO 2 INSTANCE — hai Host cùng giu MOT mon hang ───────────────────────────
    Buoc 'Giu cho 2 INSTANCE: hai Host cung DB/Redis ⇒ khong ai giu duoc cung mot mon' {
        # 📌 **NO CUOI CUA CONG #2** (checklist §7 cua ban giao): buoc ⑬ do hai request dong thoi tren
        # **MOT** Host — 🔑 do la ca DE: mot khoa kieu in-memory cung du de no xanh. Cau hoi cua cong la
        # *"hai TIEN TRINH co cung ton trong mot cho khong?"* ⇒ probe nay chay **hai** Host (5000+5001)
        # va ban 1 request vao MOI Host cung luc.
        # 🔒 Co ca CHIEU NGUOC: doi DUY NHAT `OnHand = 2` ⇒ **CA HAI** phai thanh cong. Khong co ca do thi
        # mot probe "luon bao mot thang" (vi du moi request deu bi tu choi vi ly do khac) van XANH.
        # 🚨 `D-66` (`N20`): trong khe "nha khoa phan tan → commit" request thua co the vap **HTTP 409**
        # (`AbpDbConcurrencyException`, `code = null`) du kho DU hang ⇒ hop dong la **thu lai**; probe
        # gui lai toi da 3 lan CUNG `idempotencyKey` roi moi dem. ⛔ Khong phai noi long: bat bien
        # `Reserved <= OnHand` / `Available = 0` / "dung MOT dong giu cho" giu nguyen (ca `Y7` quet tep).
        # ⚠️ Chay sau ⑮ de khong tranh cong 5000/5001 voi probe outbox 2 instance.
        $p = ChayLenh 'pwsh' @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'probe-giu-cho-2instance.ps1')) 'giu-cho-2inst.log'

        Get-Content $p.Log | Where-Object { $_ -match 'DAT|HONG|PROBE GIU CHO 2' } |
            Select-Object -First 24 | ForEach-Object { "   $_" }

        if ($p.Ma -ne 0) {
            Get-Content $p.Log | Select-String 'HONG|NGOAI LE' -Context 0,3 |
                ForEach-Object { $_.Context.PostContext | ForEach-Object { "   $_" } }
            throw "PROBE GIU CHO 2 INSTANCE DO (exit $($p.Ma)) — xem log: $($p.Log)."
        }

        Write-Output '   ✅ KHONG BAN VUOT TON XUYEN TIEN TRINH: hai instance, mot mon ⇒ dung MOT giu duoc cho.'
    }

    # ── BUOC 17: WEB ADMIN E2E — PLAYWRIGHT 8 LUONG (`WP-09`) ────────────────────────────────────
    Buoc 'Web Admin E2E: 8 luong Playwright (WP-09)' {
        # 🔑 **VI SAO PHAI LA BUOC CUA CONG (khong phai "luc nao ranh thi chay"):** 8 luong nay do dung thu ma
        # **khong lop test nao khac do duoc** — form dang nhap -> server action -> cookie httpOnly, POS mo ca
        # -> ban -> in -> ket ca, doi trang thai don tren du lieu that, va CSV tai ve (BOM + dau `;`).
        # 📌 `web-001` §97 da tra gia dung mot lan: *"probe tay thi lan sau khong ai chay"*.
        # ⚠️ Chay CUOI CUNG: `tools/e2e.ps1` **giet** tien trinh tren cong 3000/54275 de bat build hien tai
        # ⇒ khong duoc de no chay truoc cac probe dang dung Host.
        $e = ChayLenh 'pwsh' @('-NoProfile', '-File', (Join-Path $PSScriptRoot 'e2e.ps1')) 'e2e-playwright.log'

        # 🚨 `WP-12` (`N13`): `Get-Content` tra ve **CHUOI**, khong phai `MatchInfo` (nhu `Select-String`)
        # ⇒ `$_.Line` la `$null` ⇒ `.Trim()` NEM. Loi nay **chua bao gio lo** vi truoc `N12` cong luon
        # dung o buoc ⑧/⑭ ⇒ buoc ⑰ (Playwright) chua tung chay qua duong in nay.
        Get-Content $e.Log | Where-Object { $_ -match '^\s+(ok|✘|×)\s+\d|passed|failed|✅ E2E|🚨' } |
            Select-Object -First 30 | ForEach-Object { "   $($_.Trim())" }

        if ($e.Ma -ne 0) {
            Get-Content $e.Log | Select-String 'Error:|failed|✘|×' | Select-Object -First 12 |
                ForEach-Object { "   $($_.Line.Trim())" }
            throw "E2E PLAYWRIGHT DO (exit $($e.Ma)) — xem log: $($e.Log)."
        }

        Write-Output '   ✅ 8/8 luong E2E: dang nhap · tao SP · nhap kho · ban le · in · doi trang thai · ket ca · CSV.'
    }

    # ── BUOC 18: WEB ADMIN — SO ANH 27 ROUTE (`UI-41`, `D-331`, `D-332`) ──────────────────────
    Buoc 'Web Admin: so anh 27 route (UI-41 visual harness)' {
        # 🔑 **VI SAO PHAI LA BUOC CUA CONG (khong phai "luc nao ranh thi chay"):** `D-331`/`D-332` chot
        # *"so anh la hop dong"* — tu `WP-42` tro di moi WP so voi **27 anh chuan** route; mot thay doi
        # bo cuc/mau loi **khong** nam trong "danh sach anh du kien doi" cua dac ta la DO.
        # 📌 Harness **KE THUA** `playwright.config.ts` goc (bat Host DLL + `next start` cong 3000,
        # `reuseExistingServer`), giu **27 anh chuan + 27 ca axe** (`D-331`, `D-332`); can Host DLL +
        # `.next/BUILD_ID` — dieu kien da bat o `tools/e2e.ps1`.
        # ⚠️ Chay **CUOI CUNG** (sau buoc E2E Playwright): buoc tren da giet + tat server cong 3000 ⇒
        # harness tu bat server cua no (`reuseExistingServer` thay cong trong, khong tranh ai).
        Push-Location $goc
        try {
            $v = ChayLenh 'pnpm' @('--filter', '@ecommerce/admin-web', 'exec', 'playwright', 'test',
                '-c', 'e2e/visual/playwright.visual.config.ts') 'visual.log'
        }
        finally {
            Pop-Location
        }

        # 📌 In **dong ket qua** tung ca (passed/failed) — de nguoi doc thay con so THAT, khong "OK" suong.
        Get-Content $v.Log | Where-Object { $_ -match 'passed|failed|✘|×|Error:' } |
            Select-Object -First 40 | ForEach-Object { "   $($_.Trim())" }

        if ($v.Ma -ne 0) {
            # N195 TAM THOI - chan doan U52-b6, se revert. Chi ghi them log, KHONG doi ket qua cong.
        try {
            $dongMt = [System.Collections.Generic.List[string]]::new()
            $dongMt.Add("UTC: $([DateTime]::UtcNow.ToString('o'))")
            $dongMt.Add("OS: $([System.Runtime.InteropServices.RuntimeInformation]::OSDescription)")
            $dongMt.Add("TZ: $env:TZ")
            $dongMt.Add("LANG: $env:LANG")
            $dongMt.Add("LC_ALL: $env:LC_ALL")
            if (Get-Command node -ErrorAction SilentlyContinue) {
                $dongMt.Add("node: $((& node --version 2>&1 | Out-String).Trim())")
            } else { $dongMt.Add('node: (khong co)') }
            if (Get-Command pnpm -ErrorAction SilentlyContinue) {
                $dongMt.Add("pnpm: $((& pnpm --version 2>&1 | Out-String).Trim())")
                Push-Location $goc
                try {
                    $dongMt.Add("playwright: $((& pnpm --filter '@ecommerce/admin-web' exec playwright --version 2>&1 | Out-String).Trim())")
                } finally { Pop-Location }
            } else { $dongMt.Add('pnpm: (khong co)') }
            if (Get-Command fc-match -ErrorAction SilentlyContinue) {
                foreach ($ten in @('Inter', 'sans-serif', 'serif', 'monospace', 'emoji')) {
                    $dongMt.Add("fc-match ${ten}: $((& fc-match $ten 2>&1 | Out-String).Trim())")
                }
            }
            if (Get-Command fc-list -ErrorAction SilentlyContinue) {
                $dongMt.Add('fc-list : family (unique):')
                (& fc-list ':' 'family' 2>&1) | Sort-Object -Unique | ForEach-Object { $dongMt.Add("  $_") }
                foreach ($cs in @('2192', '21d2')) {
                    $dongMt.Add("fc-list ':charset=$cs' family (unique):")
                    (& fc-list ":charset=$cs" 'family' 2>&1) | Sort-Object -Unique | ForEach-Object { $dongMt.Add("  $_") }
                }
            }
            $tepMt = Join-Path $thuMucTam 'visual-moi-truong.log'
            [IO.File]::WriteAllLines($tepMt, $dongMt, [System.Text.UTF8Encoding]::new($false))
            Write-Output "   [N195] moi truong font -> $tepMt"
        } catch {
            Write-Output "   [N195] loi ghi visual-moi-truong.log: $($_.Exception.Message)"
        }

        try {
            $gocKq = Join-Path $goc 'apps/admin-web/e2e/visual/.run/test-results'
            $dongAnh = [System.Collections.Generic.List[string]]::new()
            $soAnh = 0
            if (Test-Path -LiteralPath $gocKq) {
                foreach ($f in (Get-ChildItem -LiteralPath $gocKq -Recurse -File -ErrorAction SilentlyContinue |
                        Where-Object { $_.Name -match '-(actual|diff|expected)\.png$' })) {
                    $tuongDoi = ([IO.Path]::GetRelativePath($goc, $f.FullName)).Replace('\', '/')
                    $bytes = [IO.File]::ReadAllBytes($f.FullName)
                    $dongAnh.Add("===FILE $tuongDoi $($bytes.Length)===")
                    $dongAnh.Add([Convert]::ToBase64String($bytes))
                    $soAnh++
                }
            }
            $tepAnh = Join-Path $thuMucTam 'visual-anh.log'
            [IO.File]::WriteAllLines($tepAnh, $dongAnh, [System.Text.UTF8Encoding]::new($false))
            Write-Output "   [N195] da dump $soAnh tep anh (actual/diff/expected) -> $tepAnh"
        } catch {
            Write-Output "   [N195] loi ghi visual-anh.log: $($_.Exception.Message)"
        }

            Get-Content $v.Log | Select-String 'Error:|failed|✘|×' | Select-Object -First 16 |
                ForEach-Object { "   $($_.Line.Trim())" }
            throw "SO ANH UI-41 DO (exit $($v.Ma)) — xem log: $($v.Log). Doi chieu 'danh sach anh du kien doi' cua dac ta TRUOC khi cap nhat anh chuan."
        }

        Write-Output '   ✅ 27/27 anh chuan khop (0 khac ngoai danh sach du kien doi) + 27 ca axe.'
    }
}
elseif (-not $BoQuaE2E -and -not $DayDu) {
    Write-Output ""
    Write-Output '── [BO QUA] E2E co phien (them -DayDu de chay).'
    Write-Output '   📌 Buoc nay kiem **HTML THAT** sau khi **dang nhap that** — 🔑 no bat duoc loi ma'
    Write-Output '      unit test **KHONG** bat (vi unit test chi soi DU LIEU, khong soi HTML sinh ra):'
    Write-Output '        • muc con cua menu hai tang co render khong (loi web-001 #1 — lien ket chet);'
    Write-Output '        • can cu phap ly co HIEN THI khong (loi web-001 #2 — chi nam trong chu thich Razor).'
}

# ── TONG KET ───────────────────────────────────────────────────────────────────────────────
$dongHo.Stop()

Write-Output ""
Write-Output ("════════ TAT CA PHEP KIEM DAT ({0}s) ════════" -f [Math]::Round($dongHo.Elapsed.TotalSeconds, 1))

foreach ($k in $ketQua) {
    Write-Output ("   ✅ {0,-52} {1,6}s" -f $k.Ten, $k.Giay)
}

if ($BoQuaIntegration) {
    Write-Output ""
    Write-Output '⚠️ DA BO QUA integration test ⇒ 🔒 DUNG commit voi ket qua nay.'
}

# 🔒 **DONG MAY DOC DUOC** (`XC-007` §6.2 khoan A5 — `S9` 21/10/2026).
# 📌 Vi sao them: `tools/ci-khang-dinh.ps1` phai khang dinh *"khong buoc nao bi bo qua"*. Truoc day no buoc
# phai **dem chuoi** `'✅ XONG'` — mot phep do **gian tiep**, va no vo dung neu ai doi nhan cua dong do.
# ✅ Con so do chinh script in ra la **TRUC TIEP**: *"toi da chay N buoc"* ≠ *"toi dem duoc N chuoi"*.
Write-Output ("TONG SO BUOC DAT: {0}" -f $ketQua.Count)

Write-Output ""
Write-Output "Log day du: $thuMucTam"

exit 0
