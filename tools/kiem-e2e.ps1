<#
.SYNOPSIS
    🚨 **KIEM E2E CO PHIEN DANG NHAP** — KHANG DINH HTML THAT cua cac trang admin.

.DESCRIPTION
    ══════════════════════════════════════════════════════════════════════════════════════════════════
    🔑 **VI SAO SCRIPT NAY TON TAI — VA VI SAO NO LA NO LON NHAT CON LAI.**

    O `web-001` **§97**, khi toi lam **duong goi CO PHIEN**, no **ngay lap tuc** phat hien **HAI loi san pham**
    ma **1101 unit test + 11 ca probe deu KHONG thay**:

      ① `MenuViewComponent` **CHUA BAO GIO render MUC CON** ⇒ nhom *"Van hanh"* thanh `href="#"` — mot
         **lien ket CHET**, va 🔒 nguoi dung **KHONG co loi vao** `/HanMucKenh` + `/DoiSoatThanhToan`;
      ② **Can cu phap ly `91/2025/QH15`** chi nam trong **chu thich Razor** ⇒ **KHONG render** ⇒ nguoi dung
         **va nguoi kiem toan** khong thay can cu — trong khi do la **LY DO** man hinh bi gioi han truong.

    🚨 **VI SAO CHUNG LOT QUA:** unit test chi soi **DU LIEU** (menu la gi), ⚠️ **khong** soi **HTML sinh ra**;
    va probe cu chi hoi *"chua dang nhap co bi chan khong"* — 📌 **khong** hoi *"menu co muc con khong"*.

    🔒 **VA DO LA LY DO SCRIPT NAY PHAI LA MOT BUOC THUONG TRU, KHONG PHAI SCRIPT TAY:** 📌 moi vong toi
    **phai tu viet lai** probe (hoac **quen**), ⇒ 🔑 mot cong **khong chay tu dong** thi **khong phai** cong.

    ══════════════════════════════════════════════════════════════════════════════════════════════════
    🔒 **NAM QUY TAC DUOC THI HANH TRONG SCRIPT NAY (moi cai deu la mot bai hoc da tra gia):**

    **① PHAI GIAI MA ENTITY SO TRUOC KHI SO KHOP.** 📌 `Razor` escape tieng Viet thanh `&#x110;` (`Đ`) ⇒
    `-match 'Điều hướng'` tra **FALSE DU CHUOI CO**. 🔒 Bai hoc nay da vap **BA LAN** (`sal-005` §19.5 ·
    `web-001` §97.6 · va **mot lan nua** khi viet probe). ✅ `GiaiMaHtml` lo viec do.

    **② NEO SO KHOP PHAI LA ASCII THUAN.** 🔑 Vi `Razor` escape, mot neo co dau la **neo khong dang tin**.
    📌 Nen cac neo o day la `[KHACHHANG-MAN-HINH]`, `[HANMUCKENH-MAN-HINH]`, `KHACHHANG-MAN-HINH`, …

    **③ TIEN DE PHAI DUOC KHANG DINH TRUOC KHI DO.** ⚠️ Cac form hanh dong (`Chan`/`MoChan`) **chi render khi
    co du lieu that** ⇒ 🔑 phai **gieo du lieu TRUOC**, va **khang dinh da gieo** — 📌 neu khong thi mot ca
    **DO** se bi hieu nham la *"san pham hong"* trong khi that ra **tien de thieu**.

    **④ KHONG CO LIEN KET CHET.** 🚨 `href="#"` bam vao **khong di dau** va **trong nhu hong**. ⚠️ **Nhung:**
    phai kiem **TRONG KHOI MENU** — 📌 `href="#"` **duy nhat** tren trang thuong la **dropdown cua THEME**
    (`navbar-nav`), khong phai menu cua ta (bai hoc `web-001` §97.6). ✅ Nen tach khoi menu **theo neo**
    `aria-label` **truoc**, roi moi kiem.

    **⑤ MOI THU PHAI DUOC DON DEP — KE CA KHI DO.** 🔒 Dung `try/finally`: 📌 mot ca E2E **nem giua duong**
    ma khong don se de lai **du lieu probe** ⇒ va lan sau `kiem-db.ps1` se **DO** vi **ly do vo hinh**.
    ✅ Dung `ham-tiem.ps1` de **tu khang dinh** moi cau SQL (bai hoc §25.5: *"tiem khong thanh"* va
    *"cong khong bat"* **trong giong het nhau**).

.PARAMETER BoQuaGieoDuLieu
    ⚠️ Bo qua viec gieo du lieu (📌 chi dung khi biet chac DB da co du lieu — ⚠️ **KHONG** dung trong CI).
.PARAMETER GiuWeb
    ⚠️ **KHONG** dung tien trinh Web khi xong (📌 de lai phuc vu viec kiem bang mat). 🔑 Mac dinh la **dung**.
.PARAMETER TimeoutGiay
    Cho Web len toi da bao nhieu giay (mac dinh 180).
.PARAMETER BoQuaTienDeDb
    ⚠️ Bo qua phep kiem *"DB sach truoc khi chay"* (📌 chi dung khi can chay lai nhanh).

.EXAMPLE
    pwsh -File tools\kiem-e2e.ps1
#>
[CmdletBinding()]
param(
    [switch]$BoQuaGieoDuLieu,
    [switch]$GiuWeb,
    [int]$TimeoutGiay = 180,
    [switch]$BoQuaTienDeDb
)

$ErrorActionPreference = 'Stop'

$goc = Split-Path -Parent $PSScriptRoot
$thuMucTam = Join-Path $PSScriptRoot '_tam-e2e'
New-Item -ItemType Directory -Force -Path $thuMucTam | Out-Null

# 🔑 Nap thu vien tiem: 🔒 no chi co **ham**, khong co `param` cap tep ⇒ nap an toan.
. (Join-Path $PSScriptRoot 'ham-tiem.ps1')

# 🔑 Nap thu vien "mot cho" cho cac khac biet Windows/Linux (`XC-007` P-02…P-05, `S9` 21/10/2026).
. (Join-Path $PSScriptRoot 'nen-tang.ps1')

# 📌 P-03: tren Windows phai la `curl.exe` (vi `curl` tran bi dat lam alias cua `Invoke-WebRequest`);
#    tren Linux la `curl`. 🔒 Mot bien, dung o **moi** cho goi — de khong con cho nao viet cung.
$curl = Lay-Curl

$ketQua = [System.Collections.Generic.List[object]]::new()
$web = 'http://localhost:5100'
$jar = Join-Path $thuMucTam 'cookie.txt'
$tienTrinh = $null
$tienTrinhHost = $null

function Kq {
    param([string]$Ten, [bool]$Dat, [string]$ChiTiet = '')
    $ketQua.Add([pscustomobject]@{ Ten = $Ten; Dat = $Dat; ChiTiet = $ChiTiet })
    Write-Output ("   [{0}] {1} | {2}" -f $Ten, $(if ($Dat) { 'DAT' } else { 'KHONG DAT' }), $ChiTiet)
}

<#
    🔒 **GIAI MA ENTITY SO** — ⚠️ **BAT BUOC** truoc moi phep so khop chuoi co dau.
    📌 `Razor` escape `Đ` thanh `&#x110;`, `ả` thanh `&#x1EA3;` ⇒ 🔑 so khop chuoi goc se **THAT BAI DU
    CHUOI CO**. ✅ Ho tro ca dang thap phan (`&#273;`) va dang hex (`&#x110;`).
#>
function GiaiMaHtml {
    param([string]$Html)

    $h = [regex]::Replace($Html, '&#x([0-9A-Fa-f]+);', {
            param($m)
            [string][char][Convert]::ToInt32($m.Groups[1].Value, 16)
        })

    $h = [regex]::Replace($h, '&#(\d+);', {
            param($m)
            [string][char][int]$m.Groups[1].Value
        })

    return $h
}

<#
    Dọn dấu vết KHO của phiếu trả probe (`S14-E23…E25`). Gọi **cả đầu lượt lẫn cuối lượt**: cổng kho coi số chứng từ đã có
    là gọi lại và KHÔNG ghi sổ ⇒ còn rác thì ca sổ kho XANH nhờ bút toán của lượt trước. `Id` chứng từ ngẫu nhiên nên
    `kiem-db.ps1` nhóm ⑥ không bắt được. Thứ tự: sổ cái, tồn, dòng chứng từ, chứng từ (FK `RESTRICT`).
#>
function DonKhoPhieuTra {
    Invoke-Psql -Sql @'
delete from "InvStockLedger" where "Sku" = 'K97E2E-SKU-RT' and "WarehouseId" = 'e0000000-0000-0000-0000-0000000000e6';
'@ | Out-Null

    Invoke-Psql -Sql @'
delete from "InvItems" where "Sku" = 'K97E2E-SKU-RT' and "WarehouseId" = 'e0000000-0000-0000-0000-0000000000e6';
'@ | Out-Null

    Invoke-Psql -Sql @'
delete from "InvStockDocumentLines" where "StockDocumentId" in (select "Id" from "InvStockDocuments" where "Number" like 'TH-K97E2E-RT-001-%');
'@ | Out-Null

    Invoke-Psql -Sql @'
delete from "InvStockDocuments" where "Number" like 'TH-K97E2E-RT-001-%';
'@ | Out-Null
}

<#
    Bút toán sổ cái của **một** chứng từ kho: `<MovementType>:<QuantityDelta>,…|<số dòng chứng từ được trỏ tới>`.
#>
function ButToanChungTu {
    param([string]$So)

    return (@(Invoke-Psql -Sql @"
select coalesce(string_agg(l."MovementType"::text || ':' || trim_scale(l."QuantityDelta")::text, ',' order by l."MovementType"), '') || '|' || count(distinct l."ReferenceLineId")::text
from "InvStockDocuments" d
join "InvStockDocumentLines" dl on dl."StockDocumentId" = d."Id"
join "InvStockLedger" l on l."ReferenceLineId" = dl."Id"
where d."Number" = '$So' and not l."IsDeleted";
"@) -join '').Trim()
}

<#
    🔒 **TAI TRANG VA TRA VE HTML DA GIAI MA** — dung `curl` (`curl.exe` tren Windows) voi **cookie jar**.
    ⚠️ **KHONG** dung `Invoke-WebRequest -MaximumRedirection 0`: 📌 no **nem** va **khong** lo `StatusCode`
    (bai hoc probe cu).
#>
function TaiTrang {
    param([string]$DuongDan, [string]$TepLuu)

    $ma = & $curl -s -b $jar -c $jar -o $TepLuu -w '%{http_code}' ($web + $DuongDan)
    $html = if (Test-Path $TepLuu) { [System.IO.File]::ReadAllText($TepLuu, [Text.Encoding]::UTF8) } else { '' }

    return [pscustomobject]@{ Ma = ([string]$ma).Trim(); Html = $html; HtmlGoc = $html }
}

try {
    Write-Output '=== KIEM E2E CO PHIEN DANG NHAP ==='

    # ── TIEN DE: DB phai SACH truoc khi chay ────────────────────────────────────────────────
    if (-not $BoQuaTienDeDb) {
        # 🛡️ LY DO: 🔑 neu DB **da co** du lieu probe tu lan chay truoc (vi mot lan chay **nem giua duong**),
        # thi cac ca *"co form hanh dong"* se **XANH vi du lieu CU** ⇒ 📌 mot ca **XANH vi LY DO SAI**.
        $dem = (@(Invoke-Psql -Sql @'
select count(*)::text from "CusCustomers" where "Name" like 'K97E2E%';
'@) -join '').Trim()

        # 🔑 **KIEM CA DON HANG SOT** — 📌 mot don mo coi (khach da bi xoa) cung lam ca `D8` do vi **ly do
        # vo hinh**: no **khong thuoc** khach probe nao, nhung **van** nam trong DB.
        $demDon = (@(Invoke-Psql -Sql @'
select count(*)::text from "OrdOrders" where "Number" like 'K97E2E-%';
'@) -join '').Trim()

        # 🔑 **KIEM CA NHAT KY SOT** — 📌 neu con nhat ky tu lan truoc thi ca `D9a` (mong doi **dung 1**) se
        # do vi **ly do vo hinh** (⚠️ no la `2`, khong phai vi nhat ky hong).
        $demNhatKy = (@(Invoke-Psql -Sql @'
select count(*)::text from "CusDataExportLogs" where "CustomerId" = 'e0000000-0000-0000-0000-0000000000e1';
'@) -join '').Trim()

        # 🔑 **KIEM CA KHO PROBE SOT** (`S3`) — 📌 kho probe ma con lai thi:
        #   • `/DatHang` render form ⇒ ca `S1` co the **XANH vi du lieu CU**;
        #   • `kiem-db.ps1` nhom ⑥ (tu do quet GUID `e0000000-…`) se **DO** ⇒ lan sau do vi ly do vo hinh.
        $demKho = (@(Invoke-Psql -Sql @'
select count(*)::text from "InvWarehouses" where "Id" = 'e0000000-0000-0000-0000-0000000000e6';
'@) -join '').Trim()

        if ($dem -ne '0' -or $demDon -ne '0' -or $demNhatKy -ne '0' -or $demKho -ne '0') {
            throw ("TIEN DE: con {0} khach 'K97E2E%', {1} don 'K97E2E-%', {2} nhat ky xuat, {3} kho probe trong DB ⇒ lan chay truoc KHONG don dep.`n" +
                "🚨 Dung lai va don truoc — ⚠️ neu khong thi cac ca 'co form hanh dong' se XANH VI DU LIEU CU." -f $dem, $demDon, $demNhatKy, $demKho)
        }

        # 🆕 `S7` — TIEN DE cho du lieu probe cua han muc / doi soat. 📌 Neu con lai tu lan truoc thi:
        #   • ca `S7-H4` (tong = 2 dong) se **do vi ly do vo hinh** (no la 3/4, khong phai phan trang hong);
        #   • `kiem-db.ps1` nhom ① (`InvChannelLimits` phai RONG) se **do** ⇒ lan sau di tim mot loi khong lien quan.
        $demHanMuc = (@(Invoke-Psql -Sql @'
select count(*)::text from "InvChannelLimits" where "Id" in ('e0000000-0000-0000-0000-0000000000ea','e0000000-0000-0000-0000-0000000000eb');
'@) -join '').Trim()

        $demLuot = (@(Invoke-Psql -Sql @'
select count(*)::text from "ReconRuns" where "Id" = 'e0000000-0000-0000-0000-0000000000e7';
'@) -join '').Trim()

        $demDongLech = (@(Invoke-Psql -Sql @'
select count(*)::text from "ReconRunMismatches" where "ReconRunId" = 'e0000000-0000-0000-0000-0000000000e7';
'@) -join '').Trim()

        if ($demHanMuc -ne '0' -or $demLuot -ne '0' -or $demDongLech -ne '0') {
            throw ("TIEN DE (`S7`): con {0} dong han muc probe, {1} luot doi soat probe, {2} dong lech probe ⇒ lan chay truoc KHONG don dep." -f $demHanMuc, $demLuot, $demDongLech)
        }

        Write-Output '   ✅ Tien de: khong con du lieu probe cu (khach + don + nhat ky xuat + kho).'
    }

    # ── ① DUNG WEB CU (neu co) + CHO CONG TRONG ─────────────────────────────────────────────
    # ⚠️ Phai lam TRUOC khi khoi dong: 🔑 mot tien trinh cu dang giu cong 5100 se lam `Start-Process` **that bai
    # im lang**, va ta se **do mot trang CU** (📌 bai hoc "doc ban CU" — `web-001` §97.6 #3).
    # ➕ `S8`: cong **5000** cung phai trong — vi `S8` khoi dong ca **HttpApi.Host** (trang gia lap gui IPN
    # THAT toi do). 📌 Mot Host cu con song ⇒ ta do mot **ban build CU** va ca "end-to-end" thanh **gia**.
    foreach ($cong in @(5100, 5000)) {
        foreach ($k in @(Lay-PidDangNghe -Cong $cong)) {
            Stop-Process -Id $k -Force -ErrorAction SilentlyContinue
        }
    }
    Start-Sleep -Seconds 2

    # ── ② GIAO DU LIEU (TRUOC khi do — quy tac ③) ───────────────────────────────────────────
    $idKhach = 'e0000000-0000-0000-0000-0000000000e1'

    if (-not $BoQuaGieoDuLieu) {
        # 🔑 **Gieo TRUOC khi do** vi cac nut hanh dong (`Chan`) **chi render khi co dong that**.
        # ⚠️ **TAT co bao mat** de dang nhap duoc ⇒ 🔒 phai **BAT LAI** trong `finally`.
        TiemVaoDb -Sql @'
update "AbpUsers" set "ShouldChangePasswordOnNextLogin" = false where "NormalizedUserName" = 'ADMIN';
'@ -KhongNemKhiThieuKiem | Out-Null

        TiemVaoDb -Sql @'
delete from "CusCustomers" where "Id" = 'e0000000-0000-0000-0000-0000000000e1';
'@ -KhongNemKhiThieuKiem | Out-Null

        # 🚨 **KHANG DINH PHEP TIEM DA XAY RA** (bai hoc §25.5) — 🔑 `CusCustomers` co `IsDeleted` nen phai
        # keo theo cot do, ⚠️ va ten cot phai la **THAT** (📌 doan ten cot da tra gia **BA LAN**).
        # ➕ Email/sdt o day duoc ca **D7b** doi chieu ⇒ 📌 chung phai la gia tri **CO THAT trong DB**,
        # khong phai chuoi minh tu nghi ra (🔑 neu khong thi D7b se do vi **ly do sai**).
        TiemVaoDb -Sql @'
insert into "CusCustomers" ("Id","TenantId","Name","Email","Phone","Status","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
values ('e0000000-0000-0000-0000-0000000000e1',null,'K97E2E Khach Probe','k97e2e@example.invalid','0900000001',1,'{}','k97e2e1',now(),false);
'@ -KiemSql @'
select count(*)::text from "CusCustomers" where "Id" = 'e0000000-0000-0000-0000-0000000000e1';
'@ -SoDongMongDoi 1 | Out-Null

        # 🚨 **GIE0 THEM 1 DON HANG** (`CUS-001` §20.7 #3) — 🔑 vi **phan LON** du lieu ca nhan that nam o
        # **don hang**, khong o ho so khach. ⚠️ Neu khong gieo thi ca `D8` se **khong do duoc gi**.
        # 📌 Don hang PHAI tro ve **dung khach probe** (`CustomerId`) — 🔑 neu khong thi no **khong thuoc**
        # ban xuat cua khach do, va ca kiem se do vi **ly do sai**.
        TiemVaoDb -Sql @'
delete from "OrdOrderLines" where "OrderId" = 'e0000000-0000-0000-0000-0000000000e2';
'@ -KhongNemKhiThieuKiem | Out-Null

        TiemVaoDb -Sql @'
delete from "OrdOrders" where "Id" = 'e0000000-0000-0000-0000-0000000000e2';
'@ -KhongNemKhiThieuKiem | Out-Null

        TiemVaoDb -Sql @'
insert into "OrdOrders" ("Id","TenantId","Number","ChannelCode","CustomerId","Status","PaymentStatus","Currency","Subtotal","DiscountTotal","TaxTotal","ShippingTotal","GrandTotal","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
values ('e0000000-0000-0000-0000-0000000000e2',null,'K97E2E-DON-001','web','e0000000-0000-0000-0000-0000000000e1',4,2,'VND',250000,0,0,0,250000,'{}','k97e2e2',now(),false);
'@ -KiemSql @'
select count(*)::text from "OrdOrders" where "Id" = 'e0000000-0000-0000-0000-0000000000e2';
'@ -SoDongMongDoi 1 | Out-Null

        TiemVaoDb -Sql @'
insert into "OrdOrderLines" ("Id","TenantId","OrderId","Sku","Quantity","UnitPrice","DiscountAmount","TaxAmount","CreationTime","IsDeleted")
values ('e0000000-0000-0000-0000-0000000000e3',null,'e0000000-0000-0000-0000-0000000000e2','K97E2E-SKU-01',2,125000,0,0,now(),false);
'@ -KiemSql @'
select count(*)::text from "OrdOrderLines" where "Id" = 'e0000000-0000-0000-0000-0000000000e3';
'@ -SoDongMongDoi 1 | Out-Null

        Write-Output '   ✅ Da gieo 1 khach probe (K97E2E) + 1 don hang (K97E2E-DON-001) + tat co bao mat de dang nhap.'

        # ── 🚨 `S3`: KHACH BI CHAN + 1 KHO (de trang /DatHang render duoc BIEU MAU that) ──────────
        # 🔑 **VI SAO PHAI Gieo CA KHO:** `/DatHang` chi render `<form>` khi co it nhat mot kho dang hoat
        # dong. 📌 Khong co kho thi trang hien *"Chua co kho nao"* va ta **khong** kiem duoc duong dat hang
        # that — ma do chinh la duong can kiem (`CUS-001` ADR-04: khach `Blocked` khong duoc dat).
        # ⚠️ Kho probe dung GUID trong khoi `e0000000-…` ⇒ `kiem-db.ps1` nhom ⑥ (tu do quet MOI bang PK uuid)
        # se tu bat neu con sot. ✅ Nho vay khong phai them ten bang vao danh sach viet tay nao.
        TiemVaoDb -Sql @'
delete from "InvWarehouses" where "Id" = 'e0000000-0000-0000-0000-0000000000e6';
'@ -KhongNemKhiThieuKiem | Out-Null

        TiemVaoDb -Sql @'
insert into "InvWarehouses" ("Id","TenantId","Code","Name","Address","IsActive","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
values ('e0000000-0000-0000-0000-0000000000e6',null,'K97E2E-KHO','K97E2E Kho Probe','(probe)',true,'{}','k97e2e6',now(),false);
'@ -KiemSql @'
select count(*)::text from "InvWarehouses" where "Id" = 'e0000000-0000-0000-0000-0000000000e6';
'@ -SoDongMongDoi 1 | Out-Null

        # 🚨 **KHACH DANG BI CHAN** (`Status = 2`) — tiền đề của ca "không đặt được đơn".
        # 📌 `Status` là cột **có thật**; `DungDuoc` **không** phải cột (nó là thuộc tính tính toán ở entity).
        TiemVaoDb -Sql @'
delete from "CusCustomers" where "Id" = 'e0000000-0000-0000-0000-0000000000e5';
'@ -KhongNemKhiThieuKiem | Out-Null

        TiemVaoDb -Sql @'
insert into "CusCustomers" ("Id","TenantId","Name","Email","Phone","Status","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
values ('e0000000-0000-0000-0000-0000000000e5',null,'K97E2E Khach Bi Chan','k97e2e-chan@example.invalid','0900000002',2,'{}','k97e2e5',now(),false);
'@ -KiemSql @'
select count(*)::text from "CusCustomers" where "Id" = 'e0000000-0000-0000-0000-0000000000e5' and "Status" = 2;
'@ -SoDongMongDoi 1 | Out-Null

        Write-Output '   ✅ Da gieo them: 1 kho probe (K97E2E-KHO) + 1 khach DANG BI CHAN (K97E2E-CHAN).'

        # ══════════════════════════════════════════════════════════════════════════════════════
        # 🆕 `S8` — DỮ LIỆU CHO **STOREFRONT CÔNG KHAI** + **THANH TOÁN END-TO-END**
        # ══════════════════════════════════════════════════════════════════════════════════════
        # 🔑 **VI SAO PHAI Gieo CATALOG/PRICE/STOCK:** trang chi tiet `200` chi khi san pham **Published**
        # **VA** co dong gia dang hieu luc; con duong dat hang that (`TinhVaGiuChoAsync`) **NEM** khi khong co
        # gia hoac khong du ton. 📌 Khong gieo thi ca "end-to-end toi trang ket qua" khong bao gio chay duoc —
        # va te hon: no se **do vi ly do sai** (thieu du lieu) chu khong phai vi san pham hong.
        # ⚠️ Moi GUID nam trong khoi `e0000000-…` ⇒ `kiem-db.ps1` nhom ⑥ **tu quet** neu con sot.
        #
        # 📌 HAI san pham, CO Y khac trang thai — de do **ca hai chieu**:
        #    • `e8` = **Published** (phai HIEN, `200`) — SKU `K97E2E-SKU-P1`, gia niem yet 100.000;
        #    • `ed` = **Unpublished** (phai AN, `404`) — cung co gia niem yet ⇒ 🔑 neu no van hien thi bo loc
        #      `Published` **khong co tac dung** (mot san pham khong co gia cung 404, va ta se ket luan sai).
        # 🚨 **`S8-W3` KHANG DINH DU LIEU NOI BO KHONG LOT RA HTML CONG KHAI.** 🔑 Ba gia tri duoc chon vi
        # chung **CO THAT** trong luoc do va **khong duoc phep** xuat hien:
        #    • `CatProducts.Code` = `K97E2E-SP-01` (ma noi bo — `WEB-002` ADR-03: URL cong khai dung slug);
        #    • `CatProducts.Id` (GUID — cung ADR-03: **cam** lo GUID);
        #    • chuoi `CostPrice` — 📌 `S8` ghi nhan: luc do `CostPrice` **KHONG TON TAI** trong luoc do nen
        #      rang buoc "cam lo gia von" chi duoc bao dam **bang su VANG MAT**. 🆕 **`S12` (28/10/2026) DA THEM**
        #      `PrcCostPrices` ⇒ su vang mat **khong con** bao dam gi. 🔑 Vi vay `S12-G5` **thay the** ca nay:
        #      no gieo mot **con so gia von THAT** (`777777`) roi khang dinh con so do **khong** co trong HTML
        #      cong khai — do la phep do **hai chieu** (du lieu co that ⇒ khong lot), manh hon nhieu so voi
        #      "chuoi `CostPrice` khong xuat hien".
        TiemVaoDb -Sql @'
delete from "CatProductVariants" where "Id" in ('e0000000-0000-0000-0000-0000000000e9','e0000000-0000-0000-0000-0000000000ee');
delete from "CatProducts" where "Id" in ('e0000000-0000-0000-0000-0000000000e8','e0000000-0000-0000-0000-0000000000ed');
'@ -KhongNemKhiThieuKiem | Out-Null

        TiemVaoDb -Sql @'
insert into "CatProducts" ("Id","TenantId","Code","Name","Slug","Description","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted","Status")
values ('e0000000-0000-0000-0000-0000000000e8',null,'K97E2E-SP-01','K97E2E Ao Thun','k97e2e-ao-thun','Mo ta K97E2E (khong co HTML nguy hiem).','{}','k97e2e8',now(),false,1),
       ('e0000000-0000-0000-0000-0000000000ed',null,'K97E2E-SP-02','K97E2E Hang Ngung Ban','k97e2e-ngung-ban','San pham DA NGUNG BAN.','{}','k97e2ed',now(),false,2);
'@ -KiemSql @'
select count(*)::text from "CatProducts" where "Id" in ('e0000000-0000-0000-0000-0000000000e8','e0000000-0000-0000-0000-0000000000ed');
'@ -SoDongMongDoi 2 | Out-Null

        TiemVaoDb -Sql @'
insert into "CatProductVariants" ("Id","TenantId","ProductId","Sku","Price","IsActive","CreationTime","IsDeleted")
values ('e0000000-0000-0000-0000-0000000000e9',null,'e0000000-0000-0000-0000-0000000000e8','K97E2E-SKU-P1',100000,true,now(),false),
       ('e0000000-0000-0000-0000-0000000000ee',null,'e0000000-0000-0000-0000-0000000000ed','K97E2E-SKU-P2',100000,true,now(),false);
'@ -KiemSql @'
select count(*)::text from "CatProductVariants" where "Id" in ('e0000000-0000-0000-0000-0000000000e9','e0000000-0000-0000-0000-0000000000ee');
'@ -SoDongMongDoi 2 | Out-Null

        # 🔑 Bang gia **Active** (Status = 2) va hieu luc ⇒ dung nguon gia DUY NHAT cho ca storefront lan checkout
        # (`PriceCalculationAppService` cung doc `PriceListStatus.Active`). 📌 Draft/het han thi khong tinh.
        TiemVaoDb -Sql @'
delete from "PrcPriceListItems" where "Id" in ('e0000000-0000-0000-0000-0000000000eb','e0000000-0000-0000-0000-0000000000ef');
delete from "PrcPriceLists" where "Id" = 'e0000000-0000-0000-0000-0000000000ea';
'@ -KhongNemKhiThieuKiem | Out-Null

        TiemVaoDb -Sql @'
insert into "PrcPriceLists" ("Id","TenantId","Code","Name","Scope","ChannelCode","ChannelShopId","Currency","EffectiveFrom","EffectiveTo","Priority","Status","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
values ('e0000000-0000-0000-0000-0000000000ea',null,'K97E2E-BG','K97E2E Bang gia probe',0,null,null,'VND',now() - interval '1 day',null,0,2,'{}','k97e2ea',now(),false);
'@ -KiemSql @'
select count(*)::text from "PrcPriceLists" where "Id" = 'e0000000-0000-0000-0000-0000000000ea' and "Status" = 2;
'@ -SoDongMongDoi 1 | Out-Null

        TiemVaoDb -Sql @'
insert into "PrcPriceListItems" ("Id","TenantId","PriceListId","Sku","AmountValue","CurrencyCode","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
values ('e0000000-0000-0000-0000-0000000000eb',null,'e0000000-0000-0000-0000-0000000000ea','K97E2E-SKU-P1',100000,'VND','{}','k97e2eb',now(),false),
       ('e0000000-0000-0000-0000-0000000000ef',null,'e0000000-0000-0000-0000-0000000000ea','K97E2E-SKU-P2',100000,'VND','{}','k97e2ef',now(),false);
'@ -KiemSql @'
select count(*)::text from "PrcPriceListItems" where "Id" in ('e0000000-0000-0000-0000-0000000000eb','e0000000-0000-0000-0000-0000000000ef');
'@ -SoDongMongDoi 2 | Out-Null

        # 🆕 `S12` — **GIÁ VỐN** cho SKU probe (`PRC-001` §5.2 · BR-013).
        # 🔑 VÌ SAO PHẢI GIEO: (a) `/GiaVon` phải render **dữ liệu THẬT** — nếu không, `S12-G2` chỉ chứng minh
        # *"trang 200"* chứ không chứng minh *"đọc được DB"*; (b) `S12-G5` khẳng định **đúng con số này**
        # **KHÔNG** xuất hiện trong HTML công khai.
        # 📌 Chọn `777777` — **không tròn, khác mọi giá bán** (100.000/110.000) ⇒ phép so khớp không thể
        # "xanh vì trùng số" (một con số trùng giá bán sẽ làm ca kiểm chống lộ **luôn xanh** dù giá vốn thật
        # sự bị lộ).
        # ⚠️ GUID nằm trong khối `e0000000-…` ⇒ `kiem-db.ps1` nhóm ⑥ **tự quét** nếu còn sót.
        TiemVaoDb -Sql @'
delete from "PrcCostPrices" where "Id" = 'e0000000-0000-0000-0000-0000000000f0';
'@ -KhongNemKhiThieuKiem | Out-Null

        TiemVaoDb -Sql @'
insert into "PrcCostPrices" ("Id","TenantId","Sku","AmountValue","CurrencyCode","EffectiveFrom","EffectiveTo","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
values ('e0000000-0000-0000-0000-0000000000f0',null,'K97E2E-SKU-P1',777777,'VND',(now() at time zone 'utc')::date - 1,null,'{}','k97e2ef0',now(),false);
'@ -KiemSql @'
select count(*)::text from "PrcCostPrices" where "Id" = 'e0000000-0000-0000-0000-0000000000f0' and "AmountValue" = 777777;
'@ -SoDongMongDoi 1 | Out-Null

        # 🔑 TON KHO: `TinhVaGiuChoAsync` **giu cho** ⇒ khong du ton thi don khong tao duoc. 📌 `Reserved = 0`
        # vi day la trang thai dau (chua ai giu).
        TiemVaoDb -Sql @'
delete from "InvItems" where "Id" = 'e0000000-0000-0000-0000-0000000000ec';
'@ -KhongNemKhiThieuKiem | Out-Null

        TiemVaoDb -Sql @'
insert into "InvItems" ("Id","TenantId","WarehouseId","Sku","OnHand","Reserved","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
values ('e0000000-0000-0000-0000-0000000000ec',null,'e0000000-0000-0000-0000-0000000000e6','K97E2E-SKU-P1',100,0,'{}','k97e2ec',now(),false);
'@ -KiemSql @'
select count(*)::text from "InvItems" where "Id" = 'e0000000-0000-0000-0000-0000000000ec' and "OnHand" = 100;
'@ -SoDongMongDoi 1 | Out-Null

        Write-Output '   ✅ Da gieo catalog (1 Published + 1 Unpublished) + bang gia ACTIVE + ton kho cho SKU probe.'
    }

    # ── ③ KHOI DONG WEB + CHO LEN ───────────────────────────────────────────────────────────
    $env:ASPNETCORE_ENVIRONMENT = 'Development'

    # 🚨 `XC-007` **P-04**: duong dan `bin` phai dung **dau phan cach cua he dieu hanh** — viet cung
    # `src\...\bin\Debug\net10.0` thi tren Linux `Test-Path` = false ⇒ `Start-Process` **nem** ⇒ buoc ⑧ do
    # ngay tu buoc khoi dong, va thong diep noi ve *"thu muc lam viec"*, khong noi ve *"he dieu hanh"*.
    $binWeb = Lay-DuongDanBin -TenDuAn 'eCommerce.Web'
    $logWeb = Join-Path $thuMucTam 'web.log'

    # 🚨 `XC-007` **P-05**: `-WindowStyle` **chi co tren Windows** ⇒ dung `Start-TienTrinhAn`.
    $tienTrinh = Start-TienTrinhAn -Tep 'dotnet' -ThamSo 'eCommerce.Web.dll' -ThuMucLamViec $binWeb `
        -TepLogRa $logWeb -TepLogLoi (Join-Path $thuMucTam 'web.err')

    $cho = Join-Path $PSScriptRoot 'wait-host.ps1'
    & pwsh -NoProfile -File $cho -Url $web -LogFile $logWeb -TimeoutSeconds $TimeoutGiay -ProcessId $tienTrinh.Id |
        Select-Object -Last 1 | ForEach-Object { Write-Output ("   $_") }

    if ($LASTEXITCODE -ne 0) {
        throw ("Web KHONG len trong {0}s. Xem log: {1}" -f $TimeoutGiay, $logWeb)
    }

    # ── ③b 🆕 `S8` KHOI DONG **HttpApi.Host** (:5000) — TIEN DE CUA CA "END-TO-END THANH TOAN" ─────────
    # 🚨 **VI SAO BUOC NAY TON TAI:** trang gia lap ky IPN roi goi **endpoint THAT** `/api/webhooks/vnpay`,
    # va endpoint do nam o **tien trinh Host**, khong phai Web. 📌 Neu chi chay Web thi IPN khong toi noi
    # ⇒ trang ket qua se noi "chua thanh toan" **dung** — va ta rat de ket luan sai la *"san pham hong"*.
    # 🔒 Do do ta **khang dinh Host len** truoc khi do (wait-host), va **tat** no trong `finally`.
    $binHost = Lay-DuongDanBin -TenDuAn 'eCommerce.HttpApi.Host'
    $logHost = Join-Path $thuMucTam 'host.log'

    $tienTrinhHost = Start-TienTrinhAn -Tep 'dotnet' -ThamSo 'eCommerce.HttpApi.Host.dll' -ThuMucLamViec $binHost `
        -TepLogRa $logHost -TepLogLoi (Join-Path $thuMucTam 'host.err')

    & pwsh -NoProfile -File $cho -Url 'http://localhost:5000' -LogFile $logHost -TimeoutSeconds $TimeoutGiay -ProcessId $tienTrinhHost.Id |
        Select-Object -Last 1 | ForEach-Object { Write-Output ("   $_") }

    if ($LASTEXITCODE -ne 0) {
        throw ("HttpApi.Host KHONG len trong {0}s ⇒ ca thanh toan end-to-end se VO NGHIA. Xem log: {1}" -f $TimeoutGiay, $logHost)
    }

    # ── ④ DANG NHAP THAT (form + cookie) ────────────────────────────────────────────────────
    $trangLogin = Join-Path $thuMucTam 'login.html'
    & $curl -s -c $jar -o $trangLogin ($web + '/Account/Login') | Out-Null

    $htmlLogin = [System.IO.File]::ReadAllText($trangLogin, [Text.Encoding]::UTF8)

    # ⚠️ **KHONG doan ten truong** `__RequestVerificationToken` — 📌 doc tu **HTML that**.
    $m = [regex]::Match($htmlLogin, 'name="__RequestVerificationToken"[^>]*value="(?<t>[^"]+)"')

    if (-not $m.Success) {
        # 🔑 **KHONG** co token nghia la trang dang nhap **khong render** ⇒ 📌 moi ca sau do **VO NGHIA**
        # (⚠️ khong duoc coi la *"san pham hong"*).
        throw "Trang /Account/Login KHONG co __RequestVerificationToken ⇒ PHEP KIEM VO NGHIA (trang khong render?)."
    }

    $token = $m.Groups['t'].Value

    & $curl -s -b $jar -c $jar -o (Join-Path $thuMucTam 'login-post.html') -w '%{http_code}' -L `
        --data-urlencode ("__RequestVerificationToken=" + $token) `
        --data-urlencode 'LoginInput.UserNameOrEmailAddress=admin@abp.io' `
        --data-urlencode 'LoginInput.Password=1q2w3E*' `
        ($web + '/Account/Login') | Out-Null

    # 🚨 **KHANG DINH CO PHIEN THAT** — 🔑 `200` tren `/KhachHang` (thay vi `302` ve trang dang nhap) la
    # **bang chung duy nhat** rang cookie phien da co tac dung. ⚠️ Neu bo qua buoc nay thi **moi ca sau**
    # se do vi **ly do sai** (📌 do trang dang nhap chu khong do san pham).
    $kh = TaiTrang -DuongDan '/KhachHang' -TepLuu (Join-Path $thuMucTam 'khachhang.html')

    Kq 'B1 CO PHIEN THAT (GET /KhachHang = 200)' ($kh.Ma -eq '200') ("HTTP {0}" -f $kh.Ma)

    if ($kh.Ma -ne '200') {
        throw ("DANG NHAP THAT BAI ⇒ PHEP KIEM VO NGHIA (HTTP {0} tren /KhachHang).`n" +
            "🚨 Day la loi DANG NHAP, KHONG phai loi san pham — kiem mat khau `1q2w3E*` truoc khi ket luan." -f $kh.Ma)
    }

    # ── ⑤ DO HTML THAT ──────────────────────────────────────────────────────────────────────
    $hm = TaiTrang -DuongDan '/HanMucKenh' -TepLuu (Join-Path $thuMucTam 'hanmuc.html')
    # ⚠️ **KHONG** dat ten bien la `$home`: 🔒 PowerShell co bien **CHI-DOC** `$HOME` ⇒ script **chet giua duong**.

    $htmlKh = GiaiMaHtml $kh.Html
    $htmlHm = GiaiMaHtml $hm.Html
    $trangChu = TaiTrang -DuongDan '/' -TepLuu (Join-Path $thuMucTam 'trangchu.html')
    $htmlHome = GiaiMaHtml $trangChu.Html

    Write-Output ("   HTTP: /KhachHang={0} · /HanMucKenh={1} · /= {2}" -f $kh.Ma, $hm.Ma, $trangChu.Ma)

    # 🚨 **D1/D6 — NEO HIEN THI + CAN CU PHAP LY.** 🔑 Neo ASCII de **khong** phu thuoc cach Razor escape;
    # va can cu phap ly phai **HIEN THI** (⚠️ khong phai trong chu thich Razor — loi `web-001` #2).
    Kq 'D1 NEO [KHACHHANG-MAN-HINH] HIEN THI' ($htmlKh -match '\[KHACHHANG-MAN-HINH\]') 'neo ASCII'
    Kq 'D6 CAN CU PHAP LY 91/2025/QH15 HIEN THI' ($htmlKh -match '91/2025/QH15') 'khong nam trong chu thich Razor'
    Kq 'D2 NEO [HANMUCKENH-MAN-HINH] HIEN THI' ($htmlHm -match '\[HANMUCKENH-MAN-HINH\]') 'neo ASCII'

    # 🚨 **D3 — FORM DOI CHINH SACH + O CHON DON VI (INV-003 muc 5 viec 2).** 🔑 `DonVi` theo tung dong la no
    # so 1 ve nghiep vu; neu man hinh **khong** co o chon thi nguoi van hanh **khong dat duoc** no.
    Kq 'D3 /HanMucKenh co O CHON DON VI (INV-003)' ($htmlHm -match 'name="donVi"') 'o chon don vi theo dong'

    # 🔒 **D4 — NOI RO "0 = TAT".** ⚠️ Neu khong noi ro thi nguoi van hanh hieu nham `0` la *"chan het"*.
    Kq 'D4 /HanMucKenh NOI RO "0 = TAT"' ($htmlHm -match '0\s*=\s*TẮT') 'chong hieu nguoc'

    # 🔑 **D5 — FORM HANH DONG voi DU LIEU THAT.** ⚠️ Chi render khi co dong ⇒ 🔑 day la ly do phai **gieo
    # du lieu TRUOC** (quy tac ③).
    Kq 'D5 /KhachHang co NUT HANH DONG (voi du lieu that)' ($htmlKh -match 'Chan|MoChan') 'nut chan/go chan'

    # ── 🚨 `S3` — KHACH BI CHAN KHONG DUOC DAT HANG, DO TREN HTML THAT ───────────────────────────
    # 🔑 **VI SAO CA NAY LA CA QUAN TRONG NHAT CUA `S3`:** loi that (17/10/2026) la
    # `ChoPhepGiaoDichAsync` duoc dinh nghia ma **goi 0 noi** ⇒ 📌 khach `Blocked` **van dat duoc hang**.
    # Unit test chi chung minh *"loi goi CO MAT trong tep"*; 🔒 chi duong HTTP THAT tra loi duoc
    # *"no co CHAN that khong"* — va quan trong hon: *"co TAC DUNG PHU nao khong"* (don / luot giu cho).
    $idKhachChan = 'e0000000-0000-0000-0000-0000000000e5'

    # ① `GET /DatHang` phai render **O CHON KHACH** (tien de: kho probe da gieo o buoc ②).
    $datHang = TaiTrang -DuongDan '/DatHang' -TepLuu (Join-Path $thuMucTam 'dathang.html')
    $htmlDatHang = GiaiMaHtml $datHang.Html

    Kq 'S1 GET /DatHang = 200 VA co O CHON KHACH (name=KhachId)' `
        ($datHang.Ma -eq '200' -and $datHang.Html -match 'name="KhachId"') `
        ("HTTP {0}" -f $datHang.Ma)

    # ② Khach DANG BI CHAN phai HIEN trong o chon va duoc danh dau — 🔑 *"van hien"* la CO Y: loc o UI
    # khong phai guard, va 📌 mot khach bien mat khoi danh sach se khien nguoi van hanh tuong da xoa.
    Kq 'S2 o chon khach CO khach dang bi chan (co nhan DANG CHAN)' `
        ($htmlDatHang -match 'K97E2E Khach Bi Chan') `
        'khach bi chan van hien (guard that nam o app service)'

    # ③ Token chong gia mao lay tu CHINH trang do (khong doan, khong dung lai token trang khac).
    $mToken = [regex]::Match($datHang.Html, 'name="__RequestVerificationToken"[^>]*value="(?<t>[^"]+)"')

    if (-not $mToken.Success) {
        Kq 'S3 co __RequestVerificationToken tren /DatHang' $false 'KHONG co token ⇒ khong POST duoc'
    }
    else {
        Kq 'S3 co __RequestVerificationToken tren /DatHang' $true 'token that tu trang'

        $tokenDh = $mToken.Groups['t'].Value
        $khoaBiChan = 'K97E2E-CHAN-1'

        # 🚨 **POST THAT voi khach dang bi chan.**
        $postBiChan = & $curl -s -b $jar -c $jar -o (Join-Path $thuMucTam 'dathang-chan.html') -w '%{http_code}' `
            --data-urlencode ("__RequestVerificationToken=" + $tokenDh) `
            --data-urlencode 'KhoId=e0000000-0000-0000-0000-0000000000e6' `
            --data-urlencode 'Kenh=web' `
            --data-urlencode 'Sku=K97E2E-SKU-01' `
            --data-urlencode 'SoLuong=1' `
            --data-urlencode 'Thue=0.1' `
            --data-urlencode ("KhoaCheckout=" + $khoaBiChan) `
            --data-urlencode ("KhachId=" + $idKhachChan) `
            ($web + '/DatHang')

        $htmlChan = GiaiMaHtml ([System.IO.File]::ReadAllText((Join-Path $thuMucTam 'dathang-chan.html'), [Text.Encoding]::UTF8))

        # 🔑 Neu POST bi `400` thi do la **token/anti-forgery**, KHONG phai san pham ⇒ phai noi ro.
        Kq 'S4 POST /DatHang (khach BI CHAN) => KHONG bi 400 (token hop le)' ("$postBiChan".Trim() -ne '400') ("HTTP {0}" -f "$postBiChan".Trim())

        # 🚨 **BAT BIEN CHINH:** trang phai hien **DUNG MA** `0005` (khach dang bi chan).
        Kq 'S5 🚨 khach BI CHAN dat hang => trang loi co ma eCommerce:Customers:0005' `
            ($htmlChan -match 'eCommerce:Customers:0005') `
            'guard THAT o app service (khong phai required o HTML)'

        # 🔒 **VA KHONG DUOC TAO DON** — day moi la dieu khach hang quan tam.
        $donCuaChan = @(Invoke-Psql -Sql @'
select count(*)::text from "OrdOrders" where "Number" like 'WEB-K97E2E-CHAN%';
'@)

        $soDonChan = if ($donCuaChan.Count -gt 0) { [int]($donCuaChan[0]) } else { -1 }

        Kq 'S6 🚨 KHONG co don nao duoc tao cho khach bi chan' ($soDonChan -eq 0) ("so don = {0}" -f $soDonChan)

        # ── 🔑 CHIEU NGUOC LAI (chong "chan TAT CA" trong giong "chan DUNG") ──────────────────
        # 📌 Mot guard **luon nem** cung cho ra `0005` o ca tren. Chi chieu nguoc moi phan biet duoc.
        $khoaChoPhep = 'K97E2E-CHOPHEP-1'

        $postChoPhep = & $curl -s -b $jar -c $jar -o (Join-Path $thuMucTam 'dathang-chophep.html') -w '%{http_code}' `
            --data-urlencode ("__RequestVerificationToken=" + $tokenDh) `
            --data-urlencode 'KhoId=e0000000-0000-0000-0000-0000000000e6' `
            --data-urlencode 'Kenh=web' `
            --data-urlencode 'Sku=K97E2E-SKU-01' `
            --data-urlencode 'SoLuong=1' `
            --data-urlencode 'Thue=0.1' `
            --data-urlencode ("KhoaCheckout=" + $khoaChoPhep) `
            --data-urlencode ("KhachId=" + $idKhach) `
            ($web + '/DatHang')

        $htmlChoPhep = GiaiMaHtml ([System.IO.File]::ReadAllText((Join-Path $thuMucTam 'dathang-chophep.html'), [Text.Encoding]::UTF8))

        # 📌 Khach **khong** bi chan se di tiep va hong o buoc khac (SKU khong co gia/kho) — 🔑 do KHONG phai
        # dieu dang kiem; dieu dang kiem la **no KHONG bi chan o cong `0005`**.
        Kq 'S7 chieu nguoc: khach KHONG bi chan => KHONG phai 0005 (cong khong chan bua)' `
            ($htmlChoPhep -notmatch 'eCommerce:Customers:0005') `
            ("HTTP {0}" -f "$postChoPhep".Trim())

        # ── 🔑 VA KHACH VANG LAI phai di qua duoc cong (`ADR-03`: vang lai la hang nhat) ───────
        $khoaVangLai = 'K97E2E-VANGLAI-1'

        $postVangLai = & $curl -s -b $jar -c $jar -o (Join-Path $thuMucTam 'dathang-vanglai.html') -w '%{http_code}' `
            --data-urlencode ("__RequestVerificationToken=" + $tokenDh) `
            --data-urlencode 'KhoId=e0000000-0000-0000-0000-0000000000e6' `
            --data-urlencode 'Kenh=web' `
            --data-urlencode 'Sku=K97E2E-SKU-01' `
            --data-urlencode 'SoLuong=1' `
            --data-urlencode 'Thue=0.1' `
            --data-urlencode ("KhoaCheckout=" + $khoaVangLai) `
            --data-urlencode 'KhachId=' `
            ($web + '/DatHang')

        $htmlVangLai = GiaiMaHtml ([System.IO.File]::ReadAllText((Join-Path $thuMucTam 'dathang-vanglai.html'), [Text.Encoding]::UTF8))

        # 🚨 Ca nay chan dung loi de nhat khi viet cong: bind `""` thanh `Guid.Empty` ⇒ tra DB khong thay
        # ⇒ **chan TAT CA don vang lai** ⇒ trieu chung *"web khong ban duoc cho khach moi"*.
        Kq 'S8 🚨 khach VANG LAI khong bi 0005 chan (ADR-03)' `
            ($htmlVangLai -notmatch 'eCommerce:Customers:0005') `
            ("HTTP {0}" -f "$postVangLai".Trim())
    }

    # 🚨 **D7 — XUAT DU LIEU CA NHAN (Luat 91/2025/QH15).** 🔑 Quyen **TRUY CAP** cua chu the — neu nut nay
    # khong co thi tinh nang **khong ton tai** doi voi nguoi dung (📌 *"co API"* KHONG phai *"co tinh nang"*).
    $coNutXuat = $htmlKh -match 'XuatDuLieu'
    Kq 'D7 /KhachHang co NUT "Xuat du lieu" (Luat 91/2025/QH15)' $coNutXuat 'loi vao tinh nang xuat'

    if ($coNutXuat) {
        # ① Tai TEP THAT qua cookie phien ⇒ 🔑 do **duong di THAT cua nguoi dung**, khong phai goi API truc tiep.
        $tepXuat = Join-Path $thuMucTam 'xuat-du-lieu.json'
        # 🚨 **PHAI GUI `lyDo`** (`CUS-001` §26): 🔑 ly do la **BAT BUOC** ⇒ ⚠️ thieu no thi guard o app service
        # **NEM** ⇒ `500`, 📌 va ca D7 se do **vi ly do dung** (khong phai loi san pham).
        # 🔒 Va day chinh la dieu ta muon: **khong the** xuat PII ma khong ghi ly do.
        $lyDoXuat = 'K97E2E khach yeu cau qua dien thoai'
        $urlXuat = $web + "/KhachHang/XuatDuLieu/" + $idKhach + "?lyDo=" + [uri]::EscapeDataString($lyDoXuat)

        # 🚨 **BAI HOC PowerShell (DO DUOC o `CUS-001` §26.5) — `?` LA ALIAS CUA `Where-Object`:**
        # ⚠️ Chuoi `"$idKhach?lyDo="` **KHONG** cho `idKhach` + `?lyDo=` — 🔒 no bi hieu la **pipeline**
        # `$idKhach | ?lyDo=` ⇒ 📌 ket qua chi con **`=`**.
        # 🔑 **HAU QUA DO DUOC:** URL thanh `/KhachHang/XuatDuLieu/=K97E2E%20...` ⇒ `{id}` **rong** ⇒
        # ⚠️ guard `lyDo` **NEM** ⇒ **`HTTP 500`** ⇒ 📌 va toi **suyt ket luan rang guard cua san pham sai**
        # (🔒 trong khi san pham dung; **phep do cua toi** moi sai).
        # ✅ **CACH DUNG (da do ca bon):** noi bang `+` · hoac `"${idKhach}?lyDo="` (ngoac nhon) ·
        # hoac `"$($idKhach)?lyDo="`. ➕ Va **tranh** `"?..."` ngay sau mot bien trong ngoi suy.
        # 📌 Ghi lai o day vi 🔑 **nơi nguy hiem nhat la query string** — dung cho moi URL co tham so.

        $maXuat = ([string](& $curl -s -b $jar -c $jar -o $tepXuat -w '%{http_code}' $urlXuat)).Trim()

        $jsonXuat = if (Test-Path $tepXuat) { [System.IO.File]::ReadAllText($tepXuat, [Text.Encoding]::UTF8) } else { '' }

        Kq 'D7a GET /KhachHang/XuatDuLieu/{id} tra 200' ($maXuat -eq '200') ("HTTP " + $maXuat)

        if ($maXuat -eq '200') {
            # ② 🔒 **KHANG DINH NOI DUNG** — 📌 mot tep 200 ma **rong** thi tinh nang **khong** hoat dong,
            # nhung `HTTP 200` **mot minh** se bao **DAT** (dung loai *"XANH vi LY DO SAI"*).
            Kq 'D7b tep xuat chua PII THAT (email + sdt)' `
                (($jsonXuat -match 'k97e2e@example.invalid') -and ($jsonXuat -match '0900000001')) `
                'email + sdt cua khach probe'

            # 🔑 Moi dong PHAI co `nguon` + `lyDo` — 📌 ban xuat khong co nguon thi **khong kiem chung duoc**,
            # va nguoi van hanh khong tra loi duoc *"sao cac anh co cai nay?"* (muc dich xu ly).
            Kq 'D7c MOI dong co `nguon` + `lyDo` (kiem chung duoc)' `
                (($jsonXuat -notmatch '"nguon":\s*""') -and ($jsonXuat -notmatch '"lyDo":\s*""')) `
                'khong co dong nao thieu nguon/lyDo'

            # 🔒 Canh bao **tai lieu mat** phai co TRONG CHINH TEP — 📌 khong chi trong tai lieu ky thuat.
            Kq 'D7d tep xuat co CANH BAO "tai lieu mat" + can cu luat' `
                (($jsonXuat -match 'TAI LIEU MAT') -and ($jsonXuat -match '91/2025/QH15')) `
                'canh bao nam TRONG tep nguoi dung nhan'

            # ══════════════════════════════════════════════════════════════════════════════════════
            # 🚨 **D8 — DON HANG TRONG BAN XUAT** (`CUS-001` §20.7 #3).
            # 🔑 **VI SAO DAY LA CA QUAN TRONG NHAT SAU D7:** *"toi da mua gi?"* moi la **ly do** chu the
            # du lieu hoi — 📌 mot ban xuat chi co *"ten, email, sdt"* la **thieu hut nghiem trong**.
            # ⚠️ Va ca nay do **du lieu THAT trong DB**, khong phai chuoi trong ma nguon.
            # ══════════════════════════════════════════════════════════════════════════════════════
            Kq 'D8a ban xuat CO don hang (so don > 0)' ($jsonXuat -match '"tongSoDon":\s*[1-9]') 'tongSoDon > 0'

            Kq 'D8b don hang co MA DON that + kenh + tong tien' `
                (($jsonXuat -match 'K97E2E-DON-001') -and ($jsonXuat -match '"maKenh":\s*"web"') -and ($jsonXuat -match '250000')) `
                'ma don + kenh + tong tien'

            Kq 'D8c dong hang co SKU that + so luong' `
                (($jsonXuat -match 'K97E2E-SKU-01') -and ($jsonXuat -match '"soLuong":\s*2')) `
                'SKU + so luong'

            # 🚨 **KHONG CAT BOT** — 🔑 neu `donHangBiCat = true` thi ca nay **khong** ap dung (⚠️ va script
            # phai **noi ro** no khong kiem duoc, chu **khong** duoc coi la DAT).
            $coCat = $jsonXuat -match '"donHangBiCat":\s*true'
            Kq 'D8d ban xuat KHONG bi cat (chi 1 don < tran 200)' (-not $coCat) ("biCat=" + $coCat)

            # 🔑 **MOI DONG HANG CO `NGUON`** — 📌 cung bat bien nhu `CacDong`: ban xuat khong co nguon thi
            # **khong kiem chung duoc**.
            Kq 'D8e dong hang co `nguon` (kiem chung duoc)' ($jsonXuat -match 'OrdOrderLines\.Sku') 'nguon = OrdOrderLines.*'

            # ══════════════════════════════════════════════════════════════════════════════════════
            # 🚨 **D9 — NHAT KY KIEM TOAN** (`CUS-001` §22).
            # 🔑 **VI SAO CA NAY QUAN TRONG:** cau hoi luat la *"**AI** da xuat du lieu cua toi, **KHI NAO**,
            # **BAO NHIEU LAN**"*. 🔒 Log **KHONG** tra loi duoc (bi xoay vong, khong tra cuu duoc, nam NGOAI
            # giao dich) ⇒ 📌 phai co **BANG TRA DUOC**.
            # ⚠️ Va ca nay do **DB THAT**, khong phai ma nguon: 🔑 mot repository duoc tiem ma **khong ghi**
            # thi ban xuat van `200` — 📌 ta chi biet khi **doc bang**.
            # ══════════════════════════════════════════════════════════════════════════════════════
            $soNhatKy = (@(Invoke-Psql -Sql @'
select count(*)::text from "CusDataExportLogs" where "CustomerId" = 'e0000000-0000-0000-0000-0000000000e1';
'@) -join '').Trim()

            Kq 'D9a DB CO dong nhat ky xuat (bang CusDataExportLogs)' ($soNhatKy -eq '1') ("soDong=" + $soNhatKy)

            # 🔑 **NOI DUNG phai dung** — ⚠️ mot dong **rong** cung lam `count = 1` ⇒ 📌 phai kiem tung truong.
            # 🚨 **DOC GIA TRI `LyDo`, KHONG phai `is null`** — ⚠️ **BAY PHEP DO (da mac that o §26.5):**
            # ban dau cau nay doc `("LyDo" is null)::text` ⇒ 🔒 no tra **`true`/`false`**, **KHONG** tra
            # gia tri ⇒ 📌 ca `D9f` (kiem ly do **duoc luu**) **khong bao gio** doc duoc ly do ⇒ ⚠️ no DO
            # **du san pham dung**.
            # 🔑 **Bai hoc:** khi mot truong duoc **kiem**, phai doc **GIA TRI** cua no — 📌 `is null` chi tra
            # loi *"co hay khong"*, 🔒 va cau hoi o day la *"gia tri la gi"*.
            $nhatKy = (@(Invoke-Psql -Sql @'
select "NguoiXuat" || '|' || "SoDongHoSo"::text || '|' || "SoDonHang"::text || '|' || "DonHangBiCat"::text || '|' || coalesce("LyDo", '(khong co)') from "CusDataExportLogs" where "CustomerId" = 'e0000000-0000-0000-0000-0000000000e1' order by "CreationTime" desc limit 1;
'@) -join '').Trim()

            Write-Output ("   nhat ky = " + $nhatKy)

            # 📌 `admin` = ten dang nhap cua nguoi dang nhap (🔑 do **DB tra ve**, khong do ta doan).
            Kq 'D9b nhat ky co NGUOI XUAT that (khong rong)' ($nhatKy -match '^admin\|') 'nguoi xuat = admin'
            Kq 'D9c nhat ky co SO DON = 1 (khop ban xuat)' ($nhatKy -match '\|1\|') 'soDonHang = 1'
            Kq 'D9d nhat ky ghi donHangBiCat = false' ($nhatKy -match '\|false\|') 'khong bi cat'

            # 🚨 **D9f — LY DO DUOC LUU** (`CUS-001` §26). 🔑 Ca nay chung minh ly do **di tu UI → controller →
            # app service → nhat ky** (⚠️ khong chi duoc **kiem** roi **bo di**).
            # 📌 `LyDo` la truong **cuoi** trong cau select ⇒ 🔑 khong the trung voi phan nao khac.
            Kq 'D9f 🚨 nhat ky LUU DUOC ly do xuat (UI -> DB)' `
                ($nhatKy -match 'K97E2E khach yeu cau qua dien thoai') `
                'ly do co trong nhat ky'

            # 🚨 **D9g — GUARD: THIEU LY DO THI KHONG XUAT DUOC** (`CUS-001` §26).
            # 🔑 **CA QUAN TRONG NHAT CUA §26:** ⚠️ neu thieu ly do ma **van xuat duoc** thi rang buoc
            # **khong ton tai** — 📌 va `required` o HTML chi la **tien nghi** (🔒 script/API khong biet no).
            # ✅ Do **THANG HTTP**, khong qua form ⇒ 📌 do dung lop bao ve **that**.
            $maKhongLyDo = ([string](& $curl -s -b $jar -c $jar -o (Join-Path $thuMucTam 'khong-ly-do.txt') -w '%{http_code}' ($web + "/KhachHang/XuatDuLieu/$idKhach"))).Trim()

            Kq 'D9g 🚨 THIEU ly do ⇒ KHONG xuat duoc (guard that, khong chi required o HTML)' `
                ($maKhongLyDo -ne '200') `
                ("HTTP = " + $maKhongLyDo + " (phai KHAC 200)")

            # ➕ Va khang dinh **khong co dong nhat ky MOI** nao duoc ghi cho lan that bai do —
            # 🔑 neu co thi nhat ky **dem ca lan bi tu choi**, 📌 va do la thong tin **sai**.
            $soNhatKySau = (@(Invoke-Psql -Sql @'
select count(*)::text from "CusDataExportLogs" where "CustomerId" = 'e0000000-0000-0000-0000-0000000000e1';
'@) -join '').Trim()

            Kq 'D9h lan xuat BI TU CHOI khong ghi them nhat ky' ($soNhatKySau -eq '1') ("soNhatKy = " + $soNhatKySau + " (mong doi 1: chi cua lan xuat THANH CONG o D7)")

            # 🔒 **VA NHAT KY KHONG DUOC CHUA PII** — 🔑 no chi ghi **so lieu**, khong ghi **noi dung**.
            # ⚠️ Neu nhat ky chua PII thi ta vua **tao ban sao thu hai** cua du lieu ca nhan o mot noi **khong
            # ai kiem soat** — 📌 dung cai ma `ADR-11` cam.
            #
            # 🚨 **PHEP DO PHAI CHINH XAC (da mac that o §26.5):** ban dau toi cam **`K97E2E`** o **moi noi**
            # trong dong nhat ky ⇒ ⚠️ no DO **du san pham dung**, vi 🔑 `NguoiXuat` **that su** la
            # `K97E2E-nhanvien-b` trong ca `D10` (📌 ten **nhan vien probe**, khong phai PII cua khach).
            # ✅ **CHI** cam **PII cua KHACH** (`k97e2e@` · `0900000001` · ten khach) — 🔑 do moi la dieu
            # `ADR-11` bao ve. 📌 Con ten **nguoi xuat** thi **PHAI** co (nhat ky ma khong biet **AI** thi vo dung).
            Kq 'D9e 🚨 nhat ky KHONG chua PII cua KHACH (chi so lieu + nguoi xuat)' `
                (($nhatKy -notmatch 'k97e2e@') -and ($nhatKy -notmatch '0900000001') -and ($nhatKy -notmatch 'K97E2E Khach Probe')) `
                'khong co email/sdt/ten KHACH trong nhat ky'

            # ══════════════════════════════════════════════════════════════════════════════════════
            # 🚨 **D10 — MAN HINH NHAT KY KIEM TOAN** (`/KhachHang/NhatKy`, `CUS-001` §23).
            # 🔑 **VI SAO CA NAY CAN THIET:** o §22 bang nhat ky **da co**, nhung 🔒 mot bang chung **khong ai
            # doc duoc** thi **khong phuc vu** cau hoi nao. 📌 Ca nay do **HTML THAT** cua man hinh do.
            # ⚠️ Va no do **2 dong** (khong phai 1): 🔑 voi 1 dong thi **khong phan biet duoc** *"man hinh
            # hien dung"* voi *"man hinh chi hien dong dau"* — 📌 mot loi rat de mac.
            # ══════════════════════════════════════════════════════════════════════════════════════
            # 📌 Gieo THEM 1 dong nhat ky **co so lieu KHAC HAN** (17 dong ho so) ⇒ 🔑 de kiem duoc rang man
            # hinh hien **dung tung dong**, khong phai lap lai mot dong.
            TiemVaoDb -Sql @'
insert into "CusDataExportLogs" ("Id","TenantId","CustomerId","NguoiXuat","XuatLucUtc","SoDongHoSo","SoDonHang","DonHangBiCat","LyDo","CreationTime","CreatorId")
values ('e0000000-0000-0000-0000-0000000000e4',null,'e0000000-0000-0000-0000-0000000000e1','K97E2E-nhanvien-b','2020-01-02 03:04:05+00',17,0,false,'K97E2E ly do, co "nhay kep" trong do',now(),null);
'@ -KiemSql @'
select count(*)::text from "CusDataExportLogs" where "Id" = 'e0000000-0000-0000-0000-0000000000e4';
'@ -SoDongMongDoi 1 | Out-Null

            $trangNk = TaiTrang -DuongDan "/KhachHang/NhatKy?customerId=$idKhach" -TepLuu (Join-Path $thuMucTam 'nhatky.html')
            $htmlNk = GiaiMaHtml $trangNk.Html

            Kq 'D10a GET /KhachHang/NhatKy tra 200' ($trangNk.Ma -eq '200') ("HTTP " + $trangNk.Ma)

            # 🔑 **NEO MAN HINH** — 📌 chung minh day dung la trang nhat ky (khong phai trang khac tra 200).
            Kq 'D10b man hinh co NEO [NHATKYXUATDULIEU-MAN-HINH]' ($htmlNk -match '\[NHATKYXUATDULIEU-MAN-HINH\]') 'neo ASCII'

            # 🚨 **NOI RO QUY MO** — 🔑 quy tac (1) cua man hinh: mot bang **im lang cat bot** bien bang chung
            # thanh **ket luan sai**. 📌 Phai thay **CA HAI** con so (hien thi / tong).
            Kq 'D10c man hinh NOI RO "hien thi / tong" (chong cat bot im lang)' `
                (($htmlNk -match 'dòng đang hiển thị trên tổng') -and ($htmlNk -match '>2<')) `
                'co cau noi ro quy mo + tong = 2'

            Kq 'D10d man hinh hien CA HAI dong (nguoi xuat a VA b)' `
                (($htmlNk -match 'K97E2E-nhanvien-b') -and ($htmlNk -match 'admin')) `
                'hai dong voi hai nguoi xuat khac nhau'

            # ⚠️ Dong cu (2020) co `SoDongHoSo = 17` ⇒ 🔑 phai hien **dung 17**, khong phai lap lai so cua dong kia.
            Kq 'D10e man hinh hien DUNG so lieu tung dong (17)' ($htmlNk -match '>17<') 'SoDongHoSo = 17'

            # ✅ **KHONG bi cat** (2 < tran 100) ⇒ 📌 phai noi *"dang hien thi TAT CA"*, ⚠️ khong duoc bao dong gia.
            Kq 'D10f KHONG bi cat thi noi "tat ca" (khong bao dong gia)' `
                (($htmlNk -match 'Đang hiển thị <strong>tất cả') -and ($htmlNk -notmatch 'ĐÃ BỊ CẮT')) `
                'khong bao dong gia'

            # ══════════════════════════════════════════════════════════════════════════════════════
            # 🚨 **D11–D15 — LOC (NGAY + NGUOI XUAT)** — `CUS-001` §23.6 #4 va #6.
            # 🔑 **VI SAO PHAI DO CA HAI CHIEU:** ⚠️ mot bo loc **luon tra VE TAT CA** thi *"loc duoc"* nom
            # **dung** o moi ca chi kiem *"co thay dong X khong"*. 📌 Nen moi bo loc phai duoc do **ca**
            # *"co dong can thay"* **VA** *"KHONG co dong phai bi loai"*.
            # ⚠️ Va 🔑 **logic ngay NUA MO** (`< den + 1 ngay`) moi them o §23 **chua co test nao** —
            # 📌 do la **no ke tiep** da ghi; cac ca duoi day khoa no lai.
            #
            # 📌 **DU LIEU:** dong cu = `K97E2E-nhanvien-b` luc **2020-01-02** (17 dong ho so);
            # dong moi = `admin` luc **HOM NAY** (1 dong ho so). 🔑 Hai dong **khac ca ngay LAN nguoi xuat**
            # ⇒ do duoc **ca hai** bo loc **doc lap**.
            # ══════════════════════════════════════════════════════════════════════════════════════

            # ── ① LOC NGAY: khoang chi chua dong CU ────────────────────────────────────────────
            $trangNgay = TaiTrang -DuongDan "/KhachHang/NhatKy?customerId=$idKhach&tuNgay=2020-01-01&denNgay=2020-01-31" -TepLuu (Join-Path $thuMucTam 'nhatky-ngay.html')
            $htmlNgay = GiaiMaHtml $trangNgay.Html

            # 🚨 **TACH `<tbody>` TRUOC KHI KIEM** — 🔒 **BAT BUOC**, va day la mot bai hoc DO DUOC:
            # 📌 lan dau toi kiem `>admin<` tren **CA TRANG** ⇒ no khop **`<option>admin</option>` cua DROPDOWN**
            # ⇒ ⚠️ ca kiem **DO DU SAN PHAM DUNG** (bo loc hoat dong tot).
            # 🔑 **Cung ho voi bai hoc §97.6 #3** (`href="#"` duy nhat tren trang la **dropdown cua THEME**):
            # **phai tach dung vung TRUOC khi khang dinh** — neu khong, ta do **mot thu khac** voi thu minh tuong.
            function LayThanBang {
                param([string]$Html)
                $i = $Html.IndexOf('<tbody>')
                if ($i -lt 0) { return '' }
                $j = $Html.IndexOf('</tbody>', $i)
                if ($j -lt 0) { return '' }
                return $Html.Substring($i, $j - $i)
            }

            $thanNgay = LayThanBang $htmlNgay

            # 🔑 Chong "do MOT VUNG RONG": 🔒 neu `LayThanBang` tra `''` thi **moi** ca "KHONG co X" se
            # **XANH vi ly do SAI** (⚠️ khong co gi thi khong co gi de tim). 📌 Phai khang dinh vung do **khong rong**.
            Kq 'D11a tach duoc <tbody> (vung do KHONG rong)' ($thanNgay.Length -gt 50) ("thanBang = " + $thanNgay.Length + " ky tu")

            Kq 'D11b loc ngay [2020-01-01..2020-01-31] => 200' ($trangNgay.Ma -eq '200') ("HTTP " + $trangNgay.Ma)

            # 🔑 **CHIEU "CO"**: dong trong khoang PHAI hien.
            Kq 'D11c loc ngay GIU dong trong khoang (K97E2E-nhanvien-b)' ($thanNgay -match 'K97E2E-nhanvien-b') 'dong 2020-01-02 co mat'

            # 🚨 **CHIEU "KHONG"** — 🔑 CA QUAN TRONG HON: dong HOM NAY **phai bi loai**.
            # ⚠️ Neu bo loc **khong hoat dong** thi ca duoi day se DO ⇒ 📌 va do chinh la dieu ta can.
            $conAdmin = $thanNgay -match '>admin<'
            Kq 'D11d 🚨 loc ngay LOAI dong ngoai khoang (admin hom nay)' (-not $conAdmin) ("trong <tbody> con admin = " + $conAdmin)

            # 📌 Va tong phai la **1** — 🔑 khong chi *"khong thay admin"* ma phai **dem dung**.
            Kq 'D11e loc ngay => tong = 1 (khong chi "khong thay")' ($htmlNgay -match 'trên tổng\s*<strong>1</strong>') 'tong = 1'

            # ── ② LOC NGAY: moc `denNgay` phai BAO GOM ca ngay do (logic NUA MO) ────────────────
            # 🚨 **CA KHOA LOGIC NUA MO.** 🔒 Neu ai doi thanh `<= denNgay` (moc `00:00`) thi dong luc
            # `2020-01-02 03:04:05` se **BI MAT** khi loc `denNgay=2020-01-02` ⇒ ⚠️ va do la loai loi
            # **im lang** nguy hiem nhat voi man hinh **kiem toan**.
            # ➕ Va ca nay cung khoa **loi mui gio** (`ToUniversalTime()` dich som 7 tieng — §24.5).
            $trangMoc = TaiTrang -DuongDan "/KhachHang/NhatKy?customerId=$idKhach&tuNgay=2020-01-02&denNgay=2020-01-02" -TepLuu (Join-Path $thuMucTam 'nhatky-moc.html')
            $htmlMoc = GiaiMaHtml $trangMoc.Html
            $thanMoc = LayThanBang $htmlMoc

            Kq 'D12 🚨 denNgay BAO GOM ca ngay do (nua mo) — dong 03:04:05 van hien' `
                (($thanMoc -match 'K97E2E-nhanvien-b') -and ($htmlMoc -match 'trên tổng\s*<strong>1</strong>')) `
                'tuNgay = denNgay = 2020-01-02 van thay dong 03:04:05'

            # ── ③ LOC NGUOI XUAT ──────────────────────────────────────────────────────────────
            $trangNv = TaiTrang -DuongDan "/KhachHang/NhatKy?customerId=$idKhach&nguoiXuat=K97E2E-nhanvien-b" -TepLuu (Join-Path $thuMucTam 'nhatky-nv.html')
            $htmlNv = GiaiMaHtml $trangNv.Html
            $thanNv = LayThanBang $htmlNv

            Kq 'D13a loc nguoi xuat => 200' ($trangNv.Ma -eq '200') ("HTTP " + $trangNv.Ma)
            Kq 'D13b loc nguoi xuat GIU dong dung nguoi do' (($thanNv -match 'K97E2E-nhanvien-b') -and ($htmlNv -match 'trên tổng\s*<strong>1</strong>')) 'chi 1 dong'

            # 🚨 **CHIEU "KHONG"** — 🔑 loc theo nguoi khac thi dong `admin` **phai bi loai**.
            $conAdminNv = $thanNv -match '>admin<'
            Kq 'D13c 🚨 loc nguoi xuat LOAI dong cua nguoi khac (admin)' (-not $conAdminNv) ("trong <tbody> con admin = " + $conAdminNv)

            # 🔑 **DROPDOWN den tu DU LIEU THAT** — 📌 ca hai nguoi xuat phai co trong `<select>`.
            # ⚠️ Neu dropdown **viet cung** trong view thi no se **khong** co ten nhan vien probe.
            Kq 'D13d dropdown co CA HAI nguoi xuat THAT' `
                (($htmlNk -match 'value="K97E2E-nhanvien-b"') -and ($htmlNk -match 'value="admin"')) `
                'dropdown tu du lieu that, khong viet cung'

            # ── ④ GIU `customerId` KHI LOC ────────────────────────────────────────────────────
            # ⚠️ **BAY THAT:** neu form khong gui lai `customerId` thi bam "Loc" se **mat ngu canh khach**
            # ⇒ 📌 tra ve nhat ky cua **MOI** khach, trong khi nguoi dung **tuong** dang xem cua mot nguoi.
            Kq 'D14 form loc GIU customerId (khong mat ngu canh khach)' `
                ($htmlNk -match 'name="customerId"') `
                'co hidden customerId trong form loc'

            # ── ⑤ XUAT TEP CSV (`CUS-001` §25) ────────────────────────────────────────────────
            # 🔑 **VI SAO DO TEP THAT (khong chi doc ma nguon):** 🔒 mot action tra `File(...)` co the
            # sai **BOM**, sai **escape**, hoac sai **ten tep** — ⚠️ va `HTTP 200` **mot minh** se bao
            # **DAT** cho ca ba loi do (📌 dung loai *"XANH vi LY DO SAI"*).
            $tepCsv = Join-Path $thuMucTam 'nhatky.csv'
            $hdrCsv = Join-Path $thuMucTam 'nhatky-hdr.txt'

            # 📌 **KHONG** dung `Invoke-WebRequest`: no **giai ma** noi dung ⇒ 🔒 se **an mat BOM**
            # (⚠️ chinh thu ta can kiem). ✅ Dung `curl.exe -D` de lay header + ghi byte tho.
            & $curl -s -b $jar -c $jar -D $hdrCsv -o $tepCsv ($web + "/KhachHang/NhatKyCsv?customerId=$idKhach") | Out-Null

            Kq 'D15a tai duoc tep CSV (tep co du lieu)' ((Test-Path $tepCsv) -and ((Get-Item $tepCsv).Length -gt 50)) `
                ("bytes = " + (Get-Item $tepCsv -ErrorAction SilentlyContinue).Length)

            if (Test-Path $tepCsv) {
                $b = [IO.File]::ReadAllBytes($tepCsv)

                # 🚨 **BOM UTF-8** — 🔑 thieu no thi Excel doc tieng Viet thanh **rac**, 📌 va tep do la thu
                # **duoc gui cho co quan kiem toan**. ⚠️ `Encoding.UTF8.GetString` se **bo qua** BOM khi doc
                # ⇒ 🔒 nen phai kiem bang **BYTE THO**.
                Kq 'D15b 🚨 tep co BOM UTF-8 (EF BB BF) — Excel moi doc dung tieng Viet' `
                    ($b.Length -ge 3 -and $b[0] -eq 0xEF -and $b[1] -eq 0xBB -and $b[2] -eq 0xBF) `
                    ("3 byte dau = {0:X2} {1:X2} {2:X2}" -f $b[0], $b[1], $b[2])

                $csv = [Text.Encoding]::UTF8.GetString($b)

                $hdr = if (Test-Path $hdrCsv) { [IO.File]::ReadAllText($hdrCsv) } else { '' }

                Kq 'D15c header Content-Type = text/csv' ($hdr -match 'text/csv') 'content-type'
                Kq 'D15d header Content-Disposition co ten tep nhat-ky-...csv' `
                    ($hdr -match 'nhat-ky-xuat-du-lieu-ca-nhan-.*\.csv') 'ten tep co moc thoi gian'

                # 🔑 **DONG TIEN DE** — 📌 tep **roi khoi he thong** nen phai **tu mo ta** duoc.
                Kq 'D15e tep co DONG TIEN DE (can cu luat + KHONG chua PII)' `
                    (($csv -match '91/2025/QH15') -and ($csv -match 'KHONG chua noi dung du lieu ca nhan')) `
                    'dong tien de'

                # 🔑 **DU LIEU THAT** trong tep — ⚠️ khong chi tieu de.
                Kq 'D15f tep co DONG DU LIEU that (K97E2E-nhanvien-b + 17)' `
                    (($csv -match 'K97E2E-nhanvien-b') -and ($csv -match '"17"')) 'dong du lieu'

                # 🚨 **ESCAPE RFC 4180** — 🔑 **CA QUAN TRONG NHAT CUA D15.** 📌 `LyDo` co **dau phay VA
                # nhay kep** ⇒ 🔒 neu khong escape thi cot bi **LECH**, va ⚠️ nguoi doc **khong he biet**
                # (bang van trong hop le).
                Kq 'D15g 🚨 escape RFC 4180: dau phay + nhay kep duoc boc va nhan doi' `
                    ($csv -match '"K97E2E ly do, co ""nhay kep"" trong do"') `
                    'truong duoc boc "..." va " -> ""'

                # 🔑 **SO COT DUNG** — 📌 kiem he qua cua escape: dong tieu de phai co **8** truong.
                $dongTieuDe = @($csv -split "`r`n" | Where-Object { $_ -match '^"LucUtc"' } | Select-Object -First 1)
                $soTruong = if ($dongTieuDe.Count -gt 0) { (@([regex]::Matches($dongTieuDe[0], '","')).Count + 1) } else { 0 }
                Kq 'D15h dong tieu de co DUNG 8 truong (khong bi lech cot)' ($soTruong -eq 8) ("soTruong = " + $soTruong)

                # ⛔ **KHONG CAT** (2 < tran 100) ⇒ 🔒 tep **KHONG** duoc co dong canh bao.
                Kq 'D15i 🚨 KHONG bi cat thi tep KHONG co dong canh bao (khong bao dong gia)' `
                    ($csv -notmatch 'CANH BAO') 'khong co dong canh bao'

                # ══════════════════════════════════════════════════════════════════════════════════
                # 🚨 **D16 — CHIEU CON LAI: EP TEP BI CAT ⇒ DONG CANH BAO PHAI XUAT HIEN.**
                #
                # 🔑 **VI SAO CA NAY BAT BUOC (khong the bo qua):** ⚠️ `D15i` chi kiem *"KHONG bi cat thi
                # KHONG co canh bao"*. 🔒 Neu chi co no thi mot ban **bo han dong canh bao** van **XANH
                # toan bo** — 📌 tuc la phep kiem **khong bao gio chay** o nhanh quan trong.
                # ✅ Do **CA HAI CHIEU** la nguyen tac da dung o §24 (`D11`/`D13`): 🔑 mot phep kiem chi do
                # **mot phia** thi *"luon dung"* va *"khong hoat dong"* **trong giong het nhau**.
                #
                # 📌 `toiDa=1` trong khi co **2** dong ⇒ 🔒 buoc phai bi cat ⇒ ⛔ phai co dong canh bao.
                # ══════════════════════════════════════════════════════════════════════════════════
                $tepCat = Join-Path $thuMucTam 'nhatky-cat.csv'
                & $curl -s -b $jar -c $jar -o $tepCat ($web + "/KhachHang/NhatKyCsv?customerId=$idKhach&toiDa=1") | Out-Null

                $csvCat = if (Test-Path $tepCat) { [Text.Encoding]::UTF8.GetString([IO.File]::ReadAllBytes($tepCat)) } else { '' }

                Kq 'D16a 🚨 tep bi cat thi CO dong CANH BAO (chieu con lai)' `
                    ($csvCat -match 'CANH BAO') 'co dong canh bao'

                # 🔑 **VA DONG CANH BAO PHAI CO CA HAI CON SO** — ⚠️ *"bi cat"* ma khong noi **cat con bao nhieu**
                # thi nguoi doc **khong biet** phan thieu lon den dau.
                # 📌 **LUU Y PHEP DO:** hai con so nam **TRONG CAU** (`Chi chua 1 tren tong 2 lan xuat`)
                # ⇒ 🔑 **KHONG** kiem `"1"` (o rieng) — ⚠️ do la **phep do sai** toi da mac lan dau.
                Kq 'D16b dong canh bao co CA HAI con so (1 hien thi / 2 tong)' `
                    (($csvCat -match 'Chi chua 1 tren tong 2 lan xuat') -and ($csvCat -match 'Dang hien thi: 1 / tong 2')) `
                    'hai con so trong cau'

                # 🔑 **VA CHI CO 1 DONG DU LIEU** — 📌 chung minh `toiDa` **that su** duoc ap dung
                # (⚠️ khong chi la *"co chu CANH BAO o dau do"*).
                #
                # 🚨 **PHEP DO PHAI DUNG HAI DIEU:**
                #   (a) **THU TU SAP XEP:** `GetNhatKyXuatDuLieuAsync` sap **moi nhat TRUOC** ⇒ 🔒 `toiDa = 1`
                #       giu dong **HOM NAY** (`admin`), ⚠️ **KHONG** phai dong 2020 (`K97E2E-nhanvien-b`).
                #       📌 Lan dau toi kiem `nhanvien-b` ⇒ **0 dong** ⇒ ⚠️ **suyt ket luan rang `toiDa` khong
                #       hoat dong** — trong khi su that la **phep do cua toi sai**;
                #   (b) **MOI O DEU DUOC BOC `"`** ⇒ 🔒 neo phai bat dau bang `"` (⚠️ lan hai toi van dem **0**
                #       vi neo `^\d{4}-` **khong khop** mot dong bat dau bang `"`). 📌 Cung ho voi bai hoc
                #       *"phai tach dung VUNG / dung DINH DANG truoc khi khang dinh"* (§24.5, §97.6 #3).
                # 🔑 Cach kiem **dung**: dem **SO DONG DU LIEU** (bat ke la ai) — 📌 do moi la dieu `toiDa`
                # dieu khien.
                $soDongDuLieu = @($csvCat -split "`r`n" | Where-Object { $_ -match '^"\d{4}-\d{2}-\d{2} ' }).Count
                Kq 'D16c tep bi cat CHI co 1 dong du lieu (toiDa duoc ap dung that)' ($soDongDuLieu -eq 1) ("soDong = " + $soDongDuLieu)

                # ➕ Va khang dinh **dong nao** duoc giu — 🔑 khoa luan diem *"moi nhat truoc"* (⚠️ neu ai
                # doi thu tu sap xep thi ca nay DO, 📌 va do la chu y: nguoi kiem toan can **moi nhat truoc**).
                # 📌 Neo phai tinh **dau boc `"`** — xem (b) o tren.
                # 🔑 **IN DONG THAT khi do** — ⚠️ day la lan THU BA phep do cua toi sai; 📌 nen thay vi
                # doan them, **in ra** roi moi ket luan (🔒 cung bai hoc *"do chuoi THAT thay vi suy luan"*).
                $dongDuLieu = @($csvCat -split "`r`n" | Where-Object { $_ -match '^"\d{4}-\d{2}-\d{2} ' })
                if ($dongDuLieu.Count -gt 0) { Write-Output ("   dong du lieu trong tep bi cat = " + $dongDuLieu[0]) } else { Write-Output '   (khong co dong du lieu nao)' }

                $giuMoiNhat = $dongDuLieu.Count -gt 0 -and $dongDuLieu[0] -match '","admin",'
                Kq 'D16d dong duoc giu la dong MOI NHAT (admin hom nay)' $giuMoiNhat 'giu dong moi nhat'

                # ══════════════════════════════════════════════════════════════════════════════════
                # ➕ **D17 — DAU PHAN CACH `;` CHO EXCEL LOCALE VIET** (`S10` 21/10/2026, no `CUS-001` §27.6 #5).
                #
                # 🔑 **VI SAO PHAI DO BANG TEP THAT:** o locale dung `,` lam **dau thap phan** (tieng Viet),
                # Excel doc tep `,` thanh **DUNG MOT COT**. ⚠️ Va `HTTP 200` mot minh se bao **DAT** cho ca
                # truong hop **van la dau phay** (📌 dung loai *"XANH vi LY DO SAI"*).
                # 🔒 Vi vay phai do: (a) tep co that + BOM; (b) dau phan cach **THAT SU** doi; (c) **CHIEU
                # NGUOC** — tep dau phay **khong** duoc dung `;`; (d) gia tri la ⇒ **400** (khong im lang).
                # ══════════════════════════════════════════════════════════════════════════════════
                $tepChamPhay = Join-Path $thuMucTam 'nhatky-cham-phay.csv'
                $hdrChamPhay = Join-Path $thuMucTam 'nhatky-cham-phay-hdr.txt'

                & $curl -s -b $jar -c $jar -D $hdrChamPhay -o $tepChamPhay ($web + "/KhachHang/NhatKyCsv?customerId=$idKhach&phanCach=cham-phay") | Out-Null

                Kq 'D17a tai duoc tep CSV dau CHAM PHAY (tep co du lieu)' `
                    ((Test-Path $tepChamPhay) -and ((Get-Item $tepChamPhay).Length -gt 50)) `
                    ("bytes = " + (Get-Item $tepChamPhay -ErrorAction SilentlyContinue).Length)

                if (Test-Path $tepChamPhay) {
                    $bCP = [IO.File]::ReadAllBytes($tepChamPhay)

                    # 🔑 BOM van phai co: dau phan cach **khong** thay the viec Excel can BOM (hai viec khac nhau).
                    Kq 'D17b tep `;` VAN co BOM UTF-8 (doi dau phan cach khong lam mat BOM)' `
                        ($bCP.Length -ge 3 -and $bCP[0] -eq 0xEF -and $bCP[1] -eq 0xBB -and $bCP[2] -eq 0xBF) `
                        ("3 byte dau = {0:X2} {1:X2} {2:X2}" -f $bCP[0], $bCP[1], $bCP[2])

                    $hdrCP = if (Test-Path $hdrChamPhay) { [IO.File]::ReadAllText($hdrChamPhay) } else { '' }

                    # 🔒 Ten tep PHAI khac ⇒ 📌 tai hai ban ve cung thu muc thi biet **ban nao la ban nao**.
                    Kq 'D17c ten tep co hau to -cham-phay (khong lan voi ban dau phay)' `
                        ($hdrCP -match 'nhat-ky-xuat-du-lieu-ca-nhan-\d{8}-\d{6}-cham-phay\.csv') 'content-disposition'

                    $csvCP = [Text.Encoding]::UTF8.GetString($bCP)

                    $dongTieuDeCP = @($csvCP -split "`r`n" | Where-Object { $_ -match '^"LucUtc"' } | Select-Object -First 1)
                    $soTruongCP = if ($dongTieuDeCP.Count -gt 0) { (@([regex]::Matches($dongTieuDeCP[0], '";"')).Count + 1) } else { 0 }

                    # 🚨 **CA QUAN TRONG NHAT CUA D17:** tieu de phai phan cach bang `;` va **VAN DU 8 truong**.
                    Kq 'D17d 🚨 tieu de tep `;` phan cach bang `;` va DU 8 truong' ($soTruongCP -eq 8) ("soTruong = " + $soTruongCP)

                    # 🔑 Tep TU KHAI dau phan cach — 📌 vi no **roi khoi he thong** (nguoi nhan phai biet doc bang gi).
                    Kq 'D17e tep tu khai dau phan cach (delimiter = cham-phay)' `
                        ($csvCP -match 'Dau phan cach \(delimiter\): cham-phay') 'dong tien de'

                    # 🔒 Escape RFC 4180 phai **giong het** ban dau phay: 🔑 chi **mot** quy tac boc cho ca hai che do.
                    Kq 'D17f escape RFC 4180 van dung trong tep `;` (dau phay + nhay kep trong du lieu)' `
                        ($csvCP -match '"K97E2E ly do, co ""nhay kep"" trong do"') 'truong duoc boc'

                    # 🚨 **CHIEU NGUOC (bat buoc):** tep `;` **KHONG** duoc phan cach bang `,`, va tep `,` (D15)
                    # **KHONG** duoc phan cach bang `;`. 📌 Neu chi kiem mot phia thi mot tham so **bi bo qua**
                    # (ca hai tep deu la dau phay) van **XANH o moi ca khac**.
                    Kq 'D17g 🚨 CHIEU NGUOC: tep `;` KHONG dung `,` lam phan cach tieu de' `
                        (-not ($csvCP -match '(?m)^"LucUtc",')) 'khong co dau phay o tieu de'

                    Kq 'D17h 🚨 CHIEU NGUOC: tep dau phay (D15) KHONG dung `;` lam phan cach tieu de' `
                        (-not ($csv -match '(?m)^"LucUtc";')) 'khong co cham phay o tieu de'
                }

                # 🚨 **GIA TRI LA ⇒ 400** — ⚠️ **KHONG** im lang roi ve dau phay: 📌 mot lan go sai
                # (`?phanCach=champhay`) ma nhan tep **SAI** thi khong ai biet, va 🔒 nguoi kiem toan se
                # **tin** rang ho dang cam ban `;`.
                $tepSai = Join-Path $thuMucTam 'nhatky-phancach-sai.csv'
                $maSai = "$(& $curl -s -o $tepSai -w '%{http_code}' -b $jar -c $jar ($web + "/KhachHang/NhatKyCsv?customerId=$idKhach&phanCach=sai"))".Trim()

                Kq 'D17i 🚨 phanCach LA => 400 (khong im lang roi ve dau phay)' `
                    ($maSai -eq '400') ("HTTP " + $maSai)

                # 🔑 **UI PHAI CO LIEN KET** — 📌 neu khong, nguoi dung khong biet tinh nang ton tai
                # (🔒 va mot tinh nang khong ai tim thay thi **khong phai** tinh nang).
                Kq 'D17j man hinh nhat ky CO lien ket xuat kieu `;`' ($htmlNk -match 'phanCach=cham-phay') 'lien ket tren UI'
            }
        }
    }

    # ── ⑥ MENU HAI TANG (tach khoi menu TRUOC khi kiem — quy tac ④) ─────────────────────────
    # 🔒 **TACH KHOI MENU THEO NEO `aria-label`** — ⚠️ neu kiem `href="#"` tren **CA TRANG** thi se bat
    # **dropdown cua THEME** (`navbar-nav`) ⇒ 📌 ca kiem **DO vi LY DO SAI** (bai hoc `web-001` §97.6).
    # 🔑 **TIM NEO THEO CA HAI BAN** — ⚠️ `Razor` escape tieng Viet thanh entity so ⇒ ban **da giai ma** co
    # `Điều hướng`, con ban **goc** co `&#x110;i&#x1EC1;u`. 📌 Thu **ca hai**, va sua cuoi cung la `nav-pills`
    # (🔑 chuoi ASCII nay **khong bao gio** bi escape ⇒ la neo **dang tin nhat**).
    $iMenu = $htmlHome.IndexOf('Điều hướng quản trị')

    if ($iMenu -lt 0) { $iMenu = $kh.HtmlGoc.IndexOf('nav-pills') }
    if ($iMenu -lt 0) { $iMenu = $htmlHome.IndexOf('nav-pills') }
    if ($iMenu -lt 0) { $iMenu = $kh.HtmlGoc.IndexOf('aria-label') }

    # ⚠️ Neo co the bi escape ⇒ thu **ca** ban goc va ban da giai ma; neu van khong thay thi **khong doan**.
    if ($iMenu -lt 0) {
        # 🔑 Thu lai tren ban **GOC** (chua giai ma) — 📌 neu ban da giai ma ma khong thay, co the `aria-label`
        # nam trong **thuoc tinh** va van con entity o ban goc.
        $iMenu = $kh.HtmlGoc.IndexOf('nav-pills')
        if ($iMenu -lt 0) { $iMenu = $htmlHome.IndexOf('nav-pills') }
    }

    # 🚨🚨 **LAY KHOI MENU THEO RANH GIOI THAT — KHONG dung do dai CO DINH.**
    #
    # 📌 **LOI DA DO DUOC (17/10/2026, ngay khi viet script nay):** ban dau toi cat
    # `Substring($iMenu, 2000)` — ⚠️ **2000 KY TU CO DINH**. Va menu that **DAI HON 2200 ky tu**
    # (do duoc: nhom *"Van hanh"* nam **ngoai** cua so ⇒ `IndexOf('Van h')` tra **-1**).
    # 🔒 **Hau qua:** ca **E5** (*"khong co lien ket chet"*) **LUON XANH** — ⚠️ vi `href="#"` cua nhom nam o
    # **CUOI** menu, **ngoai** cua so. 📌 Nghia la phep kiem **tu vo hieu** dung o cho no quan trong nhat:
    # no sinh ra de bat **lien ket chet**, ma lien ket chet lai chinh la thu **bi cat mat**.
    # 🔑 Va no **im lang**: E5 bao `DAT` ⇒ 🔒 dung loai *"XANH vi LY DO SAI"* ma ca du an dang chong.
    #
    # ✅ **CACH DUNG:** cat tu neo menu den **the dong `</nav>`** — 🔑 do la **ranh gioi THAT** cua khoi menu,
    # khong phu thuoc do dai. ➕ Va neu **khong thay** `</nav>` thi phai **NOI RO** (⚠️ khong duoc cat bua).
    $khoiMenu = ''
    $coRanhGioi = $false

    if ($iMenu -ge 0) {
        # 🔑 **CAT THEO `<ul>` DAU TIEN SAU `nav-pills`** — ⚠️ **KHONG** dung `</nav>`.
        #
        # 🚨 **LOI DA DO DUOC (17/10/2026, ngay khi viet script nay):** ban dau toi cat
        # `Substring($iMenu, 2000)` (do dai **CO DINH**) ⇒ 🔒 va menu that **DAI HON 2200 ky tu**
        # (do duoc: nhom *"Van hanh"* nam **ngoai** cua so ⇒ `IndexOf('Van h')` tra **-1**)
        # ⇒ ca **E5** (*"khong co lien ket chet"*) **LUON XANH**, ⚠️ vi `href="#"` cua nhom nam o **CUOI** menu.
        # 📌 Nghia la phep kiem **tu vo hieu dung o cho no quan trong nhat** — no sinh ra de bat **lien ket chet**,
        # ma lien ket chet lai chinh la thu **bi cat mat**. 🔑 Va no **im lang** (`DAT`) ⇒ 🔒 dung loai
        # *"XANH vi LY DO SAI"* ma ca du an dang chong.
        #
        # ➕ **VA `</nav>` CUNG SAI:** `MenuViewComponent` render `<nav><ul>…</ul></nav>` — 🔑 `<ul>` **KHONG**
        # co `</ul>` dong ngay sau `</nav>`; nhung khoi `Substring` tu `nav-pills` den `</nav>` **van** dung.
        # 📌 Cai **sai that** la **do dai co dinh**. ✅ Nen: cat tu `nav-pills` den **`</nav>`** (ranh gioi that),
        # va neu **khong thay** `</nav>` thi **NOI RO** (⚠️ khong cat bua).
        $iDong = $htmlHome.IndexOf('</nav>', $iMenu)

        if ($iDong -gt $iMenu) {
            $khoiMenu = $htmlHome.Substring($iMenu, $iDong - $iMenu + '</nav>'.Length)
            $coRanhGioi = $true
        }
        else {
            # ⚠️ Khong thay the dong ⇒ **KHONG** cat bua: bao ro la **khong do duoc**.
            Write-Output '   ⚠️ Khong thay `</nav>` sau neo menu ⇒ KHONG xac dinh duoc ranh gioi khoi menu.'
        }
    }

    Write-Output ("   Khoi menu: {0} ky tu (ranh gioi `</nav>`={1})" -f $khoiMenu.Length, $coRanhGioi)

    if (-not $coRanhGioi) {
        # ⚠️ **KHONG do duoc khoi menu** ⇒ 🔒 **KHONG** duoc coi la *"khong co lien ket chet"*.
        # 📌 Day la bai hoc trung tam: *"0 tim thay"* KHONG phai *"sach"* (`kiem-db.ps1` nhom (6)).
        Kq 'E1 MENU RENDER (co neo dieu huong)' $false 'khong thay neo `aria-label`/`nav-pills` hoac the dong `</nav>`'
        Kq 'E2 MENU co MUC CHA "Van hanh"' $false 'khong do duoc (thieu ranh gioi khoi menu)'
        Kq 'E3 🚨 MENU co MUC CON /HanMucKenh' $false 'khong do duoc (thieu ranh gioi khoi menu)'
        Kq 'E5 TRONG KHOI MENU khong co lien ket chet href=hash' $false 'khong do duoc (thieu ranh gioi khoi menu)'
    }
    else {
        Kq 'E1 MENU RENDER (co neo dieu huong)' $true ("khoi menu {0} ky tu" -f $khoiMenu.Length)

        # 🚨 **E2 — MUC CHA.** 🔑 *"menu co nhom"* **KHONG** suy ra *"nhom co MUC CON"* ⇒ 📌 phai kiem **ca hai**.
        $coNhom = $khoiMenu -match 'Vận hành'
        Kq 'E2 MENU co MUC CHA "Van hanh"' $coNhom 'nhom hai tang'

        # 🚨 **E3 — MUC CON.** 🔑 **CA QUAN TRONG NHAT CUA SCRIPT NAY:** day chinh la loi `web-001` #1 —
        # `MenuDieuHuong` **co** khai muc con, `BoLocDieuHuong` **co** loc quyen cho con, ⚠️ nhung
        # `MenuViewComponent` **chi render `muc.Url`** ⇒ 📌 muc con **KHONG BAO GIO hien**, va nhom thanh
        # `href="#"` — **lien ket CHET**. 🔒 Trieu chung te nhat: trang `200`, menu render, **khong loi nao**.
        $coMucCon = $khoiMenu -match '/HanMucKenh'
        Kq 'E3 🚨 MENU co MUC CON /HanMucKenh' $coMucCon 'chong loi MenuViewComponent #1'

        # 🚨 **E5 — KHONG LIEN KET CHET.** ⚠️ Kiem **TRONG KHOI MENU** (quy tac ④).
        $coHash = $khoiMenu -match 'href="#"'
        Kq 'E5 TRONG KHOI MENU khong co lien ket chet href=hash' (-not $coHash) 'chong lien ket chet'
    }

    # ══════════════════════════════════════════════════════════════════════════════════════════
    # ⑥ 🆕 `S7` — HẠN MỨC KÊNH (LỌC KHO + PHÂN TRANG) VÀ ĐỐI SOÁT (XÁC NHẬN + RETENTION)
    #
    # 🔑 **VÌ SAO PHẢI ĐO TRÊN HTML THẬT (không phải chỉ unit test):** bốn câu hỏi của `S7` **chỉ** HTML
    # thật + DB thật trả lời được —
    #   ① **lọc theo kho có TÁC DỤNG không** và **có lọc SAI không** (đo **CẢ HAI CHIỀU**: kho A hiện, kho B
    #     ẩn) — 📌 một bộ lọc "luôn ẩn hết" và một bộ lọc đúng **trông giống hệt nhau** nếu chỉ đo một phía;
    #   ② **xác nhận lệch** có đi qua **đúng cổng quyền** và có **ghi audit thật** (ai/khi nào/vì sao) không;
    #   ③ 🚨 **thiếu ghi chú ⇒ KHÔNG được ghi gì** (guard thật, không phải `required` của HTML) — 📌 đây đúng
    #     lỗi `rec-001` §18.4: guard đúng mà UI hiện "lỗi nội bộ" thì người dùng thử lại y hệt;
    #   ④ **retention xoá ĐÚNG dòng** (đã xử lý + cũ) và **GIỮ đúng dòng** (chưa xử lý · đang chờ xác nhận ·
    #     và `ReconRuns` KHÔNG BAO GIỜ bị xoá) — 📌 luật xoá dữ liệu mà chỉ kiểm một chiều là luật **mất dữ liệu**.
    #
    # 🔒 Mọi dữ liệu gieo ở đây dùng GUID `e0000000-…-ea/eb/ec…` (cùng dải với các ca khác) và được dọn trong
    # `finally` — nếu không, `kiem-db.ps1` nhóm ①/⑥ sẽ đỏ ở lượt sau **vì lý do vô hình**.
    # ══════════════════════════════════════════════════════════════════════════════════════════
    Write-Output ''
    Write-Output '── S7: HẠN MỨC KÊNH (lọc kho + phân trang) · ĐỐI SOÁT (xác nhận + retention) ──'

    $idHanMucKho = 'e0000000-0000-0000-0000-0000000000ea'
    $idHanMucCaKenh = 'e0000000-0000-0000-0000-0000000000eb'
    $idKhoProbe = 'e0000000-0000-0000-0000-0000000000e6'

    # ── ① GIEO 2 DÒNG HẠN MỨC: một theo KHO, một CẢ KÊNH ──────────────────────────────────────
    # 📌 Hai dòng **cùng kênh** nhưng khác `WarehouseId` ⇒ ca lọc kho phân biệt được **đúng** với **sai**
    # (nếu hai dòng khác kênh thì một bộ lọc hỏng vẫn có thể "trông đúng").
    TiemVaoDb -Sql @'
insert into "InvChannelLimits" ("Id","TenantId","ChannelCode","WarehouseId","GiaTri","HanhDong","DonVi","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
values ('e0000000-0000-0000-0000-0000000000ea',null,'web','e0000000-0000-0000-0000-0000000000e6',7,0,1,'{}','k97ea',now(),false),
       ('e0000000-0000-0000-0000-0000000000eb',null,'web',null,13,0,null,'{}','k97eb',now(),false);
'@ -KiemSql @'
select count(*)::text from "InvChannelLimits" where "Id" in ('e0000000-0000-0000-0000-0000000000ea','e0000000-0000-0000-0000-0000000000eb');
'@ -SoDongMongDoi 2 | Out-Null

    # ── ② TRANG HẠN MỨC: Ô LỌC KHO + NHÃN "TRẦN AN TOÀN" + PHÂN TRANG ─────────────────────────
    $dsHanMuc = TaiTrang -DuongDan '/HanMucKenh' -TepLuu (Join-Path $thuMucTam 'hanmuc-s7.html')
    $htmlHanMuc = GiaiMaHtml $dsHanMuc.Html

    # 🚨 Nhãn theo `Q4` = A: `Percent` là **trần an toàn theo từng kho**, KHÔNG phải ngân sách của kênh.
    Kq 'S7-H1 /HanMucKenh NOI RO "tran an toan ... theo tung kho" (Q4 = A)' `
        ($htmlHanMuc -match 'trần an toàn của kênh theo từng kho') 'doi nhan UI theo quyet dinh Q4'

    Kq 'S7-H2 /HanMucKenh co O LOC KHO (name="kho")' ($htmlHanMuc -match 'name="kho"') 'o loc theo kho'

    Kq 'S7-H3 /HanMucKenh co O CHON KHO khi dat han muc (name="warehouseId")' `
        ($htmlHanMuc -match 'name="warehouseId"') 'truoc day man hinh KHONG chon duoc kho'

    Kq 'S7-H4 /HanMucKenh co PHAN TRANG (tong so dong)' `
        (($htmlHanMuc -match '\[HANMUCKENH-PHAN-TRANG\]') -and ($htmlHanMuc -match 'Tổng\s*<strong>2</strong>')) `
        'tong = 2 dong (dem TRUOC khi cat trang)'

    # ── ③ LỌC THEO KHO — ĐO **CẢ HAI CHIỀU** ──────────────────────────────────────────────────
    $locKho = TaiTrang -DuongDan ('/HanMucKenh?kho=' + $idKhoProbe) -TepLuu (Join-Path $thuMucTam 'hanmuc-loc-kho.html')
    $htmlLocKho = GiaiMaHtml $locKho.Html

    # `7` = dòng theo kho; `13` = dòng cả kênh.
    # 🚨 **NEO PHẢI CHỊU ĐƯỢC SỐ THẬP PHÂN CỦA DB** — 📌 lần chạy đầu tôi viết neo `<td class="text-end">7</td>`
    # và nó **KHÔNG BAO GIỜ khớp**: cột `GiaTri numeric` khai `HasPrecision(18,4)` ⇒ Razor in `7.0000`.
    # 🔑 Đó là **phép đo SAI**, không phải sản phẩm sai (bài học trung tâm của dự án) — ⚠️ và nó **nguy hiểm**
    # hơn một ca đỏ bình thường: ca "chiều ngược" (`-notmatch`) sẽ **XANH vì lý do sai**.
    $mau7 = 'text-end">\s*7(?:\.0+)?\s*</td>'
    $mau13 = 'text-end">\s*13(?:\.0+)?\s*</td>'

    Kq 'S7-H5 loc theo KHO => HIEN dong cua kho do' `
        ($htmlLocKho -match $mau7) 'dong theo kho (gia tri 7) PHai hien'

    Kq 'S7-H6 🚨 loc theo KHO => AN dong "ca kenh" (chieu nguoc)' `
        ($htmlLocKho -notmatch $mau13) 'neu van hien ⇒ bo loc KHONG co tac dung'

    $locCaKenh = TaiTrang -DuongDan '/HanMucKenh?kho=ca-kenh' -TepLuu (Join-Path $thuMucTam 'hanmuc-loc-cakkenh.html')
    $htmlLocCaKenh = GiaiMaHtml $locCaKenh.Html

    Kq 'S7-H7 🚨 loc "ca-kenh" => HIEN dong KHONG gan kho VA AN dong theo kho' `
        (($htmlLocCaKenh -match $mau13) -and ($htmlLocCaKenh -notmatch $mau7)) `
        'chon duoc "chi dong khong gan kho" (= mot trang thai THAT)'

    # 🔑 Hai bộ lọc phải **cùng tồn tại**: nếu form thứ hai thay form thứ nhất thì bấm Lọc sẽ **mất** điều kiện kia.
    $locHai = TaiTrang -DuongDan ('/HanMucKenh?kenh=web&kho=' + $idKhoProbe) -TepLuu (Join-Path $thuMucTam 'hanmuc-loc-hai.html')
    $htmlLocHai = GiaiMaHtml $locHai.Html

    Kq 'S7-H8 loc KENH + KHO cung luc => van dung (hai bo loc khong xoa nhau)' `
        (($htmlLocHai -match $mau7) -and ($htmlLocHai -notmatch $mau13)) `
        'kenh=web&kho=<kho>'

    # ── ③b NÚT "SỬA" ĐIỀN SẴN (nợ `INV-003` §18.7 #3) ─────────────────────────────────────────
    # 🔒 Neo ASCII: `[HANMUCKENH-SUA]` (chú thích dưới bảng) + `sua=<id>` trên liên kết.
    Kq 'S7-H9 /HanMucKenh co NUT SUA (lien ket `sua=<id>`)' `
        (($htmlLocKho -match '\[HANMUCKENH-SUA\]') -and ($htmlLocKho -match ('sua=' + $idHanMucKho))) `
        'nut Sua tro toi dung dong'

    # 🚨 **ĐO CẢ HAI CHIỀU cho form điền sẵn:** mở `?sua=<id>` ⇒ form **CÓ** giá trị của dòng đó;
    # ⚠️ và mở trang **không** `sua` ⇒ form **KHÔNG** mang giá trị đó (nếu không, "luôn điền 7" cũng xanh).
    $suaTrang = TaiTrang -DuongDan ('/HanMucKenh?kho=' + $idKhoProbe + '&sua=' + $idHanMucKho) -TepLuu (Join-Path $thuMucTam 'hanmuc-sua.html')
    $htmlSua = GiaiMaHtml $suaTrang.Html

    $mauGiaTri7 = 'name="giaTri"[^>]*value="7"'

    Kq 'S7-H10 🚨 mo ?sua=<id> => form DIEN SAN gia tri cua dong (7)' `
        ($suaTrang.Ma -eq '200' -and $htmlSua -match $mauGiaTri7) ("HTTP " + $suaTrang.Ma)

    Kq 'S7-H11 🚨 form dien san DUNG DON VI cua dong (Absolute)' `
        ($htmlSua -match 'value="Absolute"\s+selected') 'o chon don vi duoc chon san'

    Kq 'S7-H12 🚨 form dien san DUNG KHO cua dong' `
        ($htmlSua -match ('value="' + $idKhoProbe + '"\s+selected')) 'o chon kho duoc chon san'

    Kq 'S7-H13 chieu nguoc: KHONG co ?sua => form KHONG dien san 7 (khong "luon dien")' `
        ($htmlLocKho -notmatch $mauGiaTri7) 'trang thuong: value="0"'

    # ── ④ GIEO MỘT LƯỢT ĐỐI SOÁT **ĐANG CHỜ XÁC NHẬN** + 3 DÒNG LỆCH ────────────────────────
    # 🔒 Ba dòng được chọn để **phân biệt được luật retention**:
    #   • `ec` = CHƯA xử lý, **cũ** 400 ngày  ⇒ 🔒 phải GIỮ (việc còn nợ);
    #   • `ed` = ĐÃ xử lý, **cũ** 400 ngày    ⇒ 🔒 phải XOÁ (đúng đối tượng của retention);
    #   • `ee` = ĐÃ xử lý, **mới**            ⇒ 🔒 phải GIỮ (chưa tới mốc).
    $idLuot = 'e0000000-0000-0000-0000-0000000000e7'

    TiemVaoDb -Sql @'
insert into "ReconRuns" ("Id","TenantId","BatDauUtc","KetThucUtc","SoCapDaDo","SoLech","DonViNguong","GiaTriNguong","HanhDong","NguongHopLe","SoLechVuotNguong","CoVuotNguong","KetLuan","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted")
values ('e0000000-0000-0000-0000-0000000000e7',null,now() - interval '2 seconds',now(),10,2,0,0.5,1,true,1,true,2,'{}','k97e7',now(),false);
'@ -KiemSql @'
select count(*)::text from "ReconRuns" where "Id" = 'e0000000-0000-0000-0000-0000000000e7';
'@ -SoDongMongDoi 1 | Out-Null

    TiemVaoDb -Sql @'
insert into "ReconRunMismatches" ("Id","TenantId","ReconRunId","WarehouseId","Sku","OnHand","TongSoCai","ChenhLech","VuotNguong","DaXuLy","XuLyLucUtc","NguoiXuLy","LyDoXuLy","CreationTime","IsDeleted")
values ('e0000000-0000-0000-0000-0000000000ec',null,'e0000000-0000-0000-0000-0000000000e7','e0000000-0000-0000-0000-0000000000e6','K97S7-CHUA-XU-LY',90,100,-10,true,false,null,null,null,now() - interval '400 days',false),
       ('e0000000-0000-0000-0000-0000000000ed',null,'e0000000-0000-0000-0000-0000000000e7','e0000000-0000-0000-0000-0000000000e6','K97S7-DA-XU-LY-CU',50,60,-10,true,true,now() - interval '400 days','probe.s7','kiem ke cu',now() - interval '400 days',false),
       ('e0000000-0000-0000-0000-0000000000ee',null,'e0000000-0000-0000-0000-0000000000e7','e0000000-0000-0000-0000-0000000000e6','K97S7-DA-XU-LY-MOI',30,33,-3,true,true,now(),'probe.s7','kiem ke moi',now(),false);
'@ -KiemSql @'
select count(*)::text from "ReconRunMismatches" where "ReconRunId" = 'e0000000-0000-0000-0000-0000000000e7';
'@ -SoDongMongDoi 3 | Out-Null

    # ── ⑤ TRANG ĐỐI SOÁT: LƯỢT ĐANG CHỜ XÁC NHẬN + KHỐI RETENTION ────────────────────────────
    $dsDoiSoat = TaiTrang -DuongDan '/DoiSoat' -TepLuu (Join-Path $thuMucTam 'doisoat.html')
    $htmlDoiSoat = GiaiMaHtml $dsDoiSoat.Html

    Kq 'S7-D1 GET /DoiSoat = 200' ($dsDoiSoat.Ma -eq '200') ("HTTP " + $dsDoiSoat.Ma)

    Kq 'S7-D2 /DoiSoat co KHONG RETENTION (noi ro cai gi KHONG bi xoa)' `
        ($htmlDoiSoat -match '\[DOISOAT-RETENTION\]') 'khong xoa luot / dong chua xu ly / dang cho xac nhan'

    Kq 'S7-D3 /DoiSoat hien luot DANG CHO XAC NHAN' `
        ($htmlDoiSoat -match 'chờ xác nhận') 'badge "cho xac nhan"'

    $chiTiet = TaiTrang -DuongDan ('/DoiSoat/ChiTiet/' + $idLuot) -TepLuu (Join-Path $thuMucTam 'doisoat-chitiet.html')
    $htmlChiTiet = GiaiMaHtml $chiTiet.Html

    Kq 'S7-D4 GET /DoiSoat/ChiTiet/{id} = 200' ($chiTiet.Ma -eq '200') ("HTTP " + $chiTiet.Ma)

    Kq 'S7-D5 ChiTiet co FORM XAC NHAN (name="ghiChu") + noi ro KHONG sua ton kho' `
        (($htmlChiTiet -match 'name="ghiChu"') -and ($htmlChiTiet -match 'KHÔNG.{0,40}sửa tồn kho')) `
        'xac nhan = dong canh bao + audit (Q5 = A)'

    Kq 'S7-D6 ChiTiet co NEO PHAN TRANG dong lech' `
        ($htmlChiTiet -match '\[DOISOAT-PHAN-TRANG\]') 'no phan trang §18.7 #2'

    $mTokenXacNhan = [regex]::Match($chiTiet.Html, 'name="__RequestVerificationToken"[^>]*value="(?<t>[^"]+)"')

    if (-not $mTokenXacNhan.Success) {
        Kq 'S7-D7 co token chong gia mao tren trang chi tiet' $false 'KHONG co token ⇒ khong POST duoc'
    }
    else {
        Kq 'S7-D7 co token chong gia mao tren trang chi tiet' $true 'token that tu trang'
        $tokenDs = $mTokenXacNhan.Groups['t'].Value

        # 🚨 **THIẾU GHI CHÚ ⇒ KHÔNG ĐƯỢC GHI GÌ** (guard THẬT ở domain, không phải `required` của HTML).
        $postThieu = & $curl -s -b $jar -c $jar -L -o (Join-Path $thuMucTam 'xacnhan-thieu.html') -w '%{http_code}' `
            --data-urlencode ("__RequestVerificationToken=" + $tokenDs) `
            --data-urlencode ("reconRunId=" + $idLuot) `
            --data-urlencode 'ghiChu=' `
            ($web + '/DoiSoat/XacNhan')

        $htmlThieu = GiaiMaHtml ([System.IO.File]::ReadAllText((Join-Path $thuMucTam 'xacnhan-thieu.html'), [Text.Encoding]::UTF8))

        $conXacNhanSauThieu = (@(Invoke-Psql -Sql @'
select count(*)::text from "ReconRuns" where "Id" = 'e0000000-0000-0000-0000-0000000000e7' and "ConfirmedAtUtc" is not null;
'@) -join '').Trim()

        Kq 'S7-D8 🚨 xac nhan THIEU ghi chu => HIEN ma eCommerce:Recon:0005 (khong phai 500)' `
            ($htmlThieu -match 'eCommerce:Recon:0005') ("HTTP " + "$postThieu".Trim())

        Kq 'S7-D9 🚨 va KHONG ghi gi vao DB (guard that, khong phai required o HTML)' `
            ($conXacNhanSauThieu -eq '0') ("dong da xac nhan = " + $conXacNhanSauThieu + " (mong doi 0)")

        # ✅ XÁC NHẬN ĐỦ: ghi chú + đúng người dùng hiện tại (lấy từ principal, KHÔNG từ form).
        $postDu = & $curl -s -b $jar -c $jar -L -o (Join-Path $thuMucTam 'xacnhan-du.html') -w '%{http_code}' `
            --data-urlencode ("__RequestVerificationToken=" + $tokenDs) `
            --data-urlencode ("reconRunId=" + $idLuot) `
            --data-urlencode 'ghiChu=K97S7 da kiem ke kho va khop lai so (E2E)' `
            ($web + '/DoiSoat/XacNhan')

        $dongSauXacNhan = (@(Invoke-Psql -Sql @'
select "ConfirmedByUserId"::text || '|' || coalesce("ConfirmNote",'') from "ReconRuns" where "Id" = 'e0000000-0000-0000-0000-0000000000e7' and "ConfirmedAtUtc" is not null;
'@) -join '').Trim()

        $idAdmin = (@(Invoke-Psql -Sql @'
select "Id"::text from "AbpUsers" where "NormalizedUserName" = 'ADMIN';
'@) -join '').Trim()

        Kq 'S7-D10 🚨 xac nhan DU => DB ghi THAT: nguoi xac nhan = admin + ghi chu' `
            ($dongSauXacNhan -eq ($idAdmin + '|K97S7 da kiem ke kho va khop lai so (E2E)')) `
            ("DB = " + $dongSauXacNhan)

        # 🔒 Chiều ngược: sau khi xác nhận, màn hình KHÔNG còn form xác nhận (không cho "xác nhận lại").
        $chiTietSau = TaiTrang -DuongDan ('/DoiSoat/ChiTiet/' + $idLuot) -TepLuu (Join-Path $thuMucTam 'doisoat-sau.html')
        $htmlSau = GiaiMaHtml $chiTietSau.Html

        Kq 'S7-D11 sau khi xac nhan => hien "Da xac nhan" va KHONG con form' `
            (($htmlSau -match 'Đã xác nhận') -and ($htmlSau -notmatch 'name="ghiChu"')) `
            'chong xac nhan lap vo ich'

        # 🆕 TÊN người xác nhận (thay GUID) — 📌 neo ASCII để **không** đo bằng chuỗi "admin" trần
        # (⛔ `>admin<` còn khớp `<option>` của dropdown tài khoản ở layout — bài học §5.2).
        Kq 'S7-D12 🚨 hien TEN nguoi xac nhan (admin) thay vi chi GUID' `
            ($htmlSau -match '\[DOISOAT-NGUOI-XAC-NHAN\][\s\S]{0,120}?<strong>admin</strong>') `
            'tra ten tu AbpUsers o app service'

        # 🔒 Và **trang danh sách** cũng phải hiện tên (nếu chỉ trang chi tiết có thì người trực vẫn phải bấm vào).
        $dsSau = TaiTrang -DuongDan '/DoiSoat?chiChoXacNhan=false' -TepLuu (Join-Path $thuMucTam 'doisoat-ds-sau.html')
        $htmlDsSau = GiaiMaHtml $dsSau.Html

        Kq 'S7-D13 🚨 trang DANH SACH cung hien TEN nguoi xac nhan' `
            ($htmlDsSau -match '\[DOISOAT-NGUOI-XAC-NHAN\][\s\S]{0,120}?<strong>admin</strong>') `
            ("HTTP " + $dsSau.Ma)
    }

    # ── ⑥ RETENTION: XEM TRƯỚC **KHÔNG XOÁ**, DỌN THẬT **XOÁ ĐÚNG DÒNG** ──────────────────────
    $mTokenDon = [regex]::Match($dsDoiSoat.Html, 'name="__RequestVerificationToken"[^>]*value="(?<t>[^"]+)"')

    if (-not $mTokenDon.Success) {
        Kq 'S7-R1 co token tren form don dep' $false 'KHONG co token ⇒ khong POST duoc'
    }
    else {
        Kq 'S7-R1 co token tren form don dep' $true 'token that tu /DoiSoat'
        $tokenDon = $mTokenDon.Groups['t'].Value

        $demCuTruoc = (@(Invoke-Psql -Sql @'
select count(*)::text from "ReconRunMismatches" where "ReconRunId" = 'e0000000-0000-0000-0000-0000000000e7';
'@) -join '').Trim()

        # ① XEM TRƯỚC — 🔒 mặc định `true`: một lời gọi thiếu tham số KHÔNG được xoá dữ liệu.
        $postXemTruoc = & $curl -s -b $jar -c $jar -L -o (Join-Path $thuMucTam 'don-xemtruoc.html') -w '%{http_code}' `
            --data-urlencode ("__RequestVerificationToken=" + $tokenDon) `
            --data-urlencode 'soNgay=180' `
            --data-urlencode 'chiXemTruoc=true' `
            ($web + '/DoiSoat/DonDep')

        $htmlXemTruoc = GiaiMaHtml ([System.IO.File]::ReadAllText((Join-Path $thuMucTam 'don-xemtruoc.html'), [Text.Encoding]::UTF8))

        $demSauXemTruoc = (@(Invoke-Psql -Sql @'
select count(*)::text from "ReconRunMismatches" where "ReconRunId" = 'e0000000-0000-0000-0000-0000000000e7';
'@) -join '').Trim()

        Kq 'S7-R2 XEM TRUOC => bao dung che do va so dong du dieu kien' `
            (($htmlXemTruoc -match 'XEM TRƯỚC') -and ($htmlXemTruoc -match 'đủ điều kiện')) `
            ("HTTP " + "$postXemTruoc".Trim())

        Kq 'S7-R3 🚨 XEM TRUOC => KHONG xoa dong nao (kiem tra DB, khong tin thong bao)' `
            ($demSauXemTruoc -eq $demCuTruoc) ("truoc = {0} · sau = {1}" -f $demCuTruoc, $demSauXemTruoc)

        # ② DỌN THẬT.
        $postDonThat = & $curl -s -b $jar -c $jar -L -o (Join-Path $thuMucTam 'don-that.html') -w '%{http_code}' `
            --data-urlencode ("__RequestVerificationToken=" + $tokenDon) `
            --data-urlencode 'soNgay=180' `
            --data-urlencode 'chiXemTruoc=false' `
            ($web + '/DoiSoat/DonDep')

        $htmlDonThat = GiaiMaHtml ([System.IO.File]::ReadAllText((Join-Path $thuMucTam 'don-that.html'), [Text.Encoding]::UTF8))

        # 🚨 ĐO **CẢ HAI CHIỀU** trên dữ liệu thật: dòng cũ-đã-xử-lý MẤT, hai dòng còn lại PHẢI CÒN.
        $conDongCuDaXuLy = (@(Invoke-Psql -Sql @'
select count(*)::text from "ReconRunMismatches" where "Id" = 'e0000000-0000-0000-0000-0000000000ed';
'@) -join '').Trim()

        $conDongCuChuaXuLy = (@(Invoke-Psql -Sql @'
select count(*)::text from "ReconRunMismatches" where "Id" = 'e0000000-0000-0000-0000-0000000000ec';
'@) -join '').Trim()

        $conDongMoiDaXuLy = (@(Invoke-Psql -Sql @'
select count(*)::text from "ReconRunMismatches" where "Id" = 'e0000000-0000-0000-0000-0000000000ee';
'@) -join '').Trim()

        $conLuot = (@(Invoke-Psql -Sql @'
select count(*)::text from "ReconRuns" where "Id" = 'e0000000-0000-0000-0000-0000000000e7';
'@) -join '').Trim()

        Kq 'S7-R4 🚨 DON THAT => XOA dong DA XU LY va CU hon moc' `
            ($conDongCuDaXuLy -eq '0') ("con = " + $conDongCuDaXuLy + " (mong doi 0)")

        Kq 'S7-R5 🚨 DON THAT => GIU dong CHUA XU LY (du cu hon moc) — viec con no' `
            ($conDongCuChuaXuLy -eq '1') ("con = " + $conDongCuChuaXuLy + " (mong doi 1)")

        Kq 'S7-R6 🚨 DON THAT => GIU dong MOI hon moc' `
            ($conDongMoiDaXuLy -eq '1') ("con = " + $conDongMoiDaXuLy + " (mong doi 1)")

        Kq 'S7-R7 🚨 DON THAT => KHONG dung toi LUOT QUET (ReconRuns la ban tong hop)' `
            ($conLuot -eq '1') ("con = " + $conLuot + " (mong doi 1)")

        # ③ `soNgay = 0` ⇒ 🔒 NÉM `0006` (0 = TẮT, KHÔNG phải "xoá hết") và KHÔNG xoá gì thêm.
        $postKhongHopLe = & $curl -s -b $jar -c $jar -L -o (Join-Path $thuMucTam 'don-0.html') -w '%{http_code}' `
            --data-urlencode ("__RequestVerificationToken=" + $tokenDon) `
            --data-urlencode 'soNgay=0' `
            --data-urlencode 'chiXemTruoc=false' `
            ($web + '/DoiSoat/DonDep')

        $htmlKhongHopLe = GiaiMaHtml ([System.IO.File]::ReadAllText((Join-Path $thuMucTam 'don-0.html'), [Text.Encoding]::UTF8))

        $conDongCuChuaXuLy2 = (@(Invoke-Psql -Sql @'
select count(*)::text from "ReconRunMismatches" where "Id" = 'e0000000-0000-0000-0000-0000000000ec';
'@) -join '').Trim()

        Kq 'S7-R8 🚨 soNgay = 0 => HIEN ma eCommerce:Recon:0006 (0 = TAT, khong phai "xoa het")' `
            ($htmlKhongHopLe -match 'eCommerce:Recon:0006') ("HTTP " + "$postKhongHopLe".Trim())

        Kq 'S7-R9 va KHONG xoa them dong nao' `
            ($conDongCuChuaXuLy2 -eq '1') ("con = " + $conDongCuChuaXuLy2 + " (mong doi 1)")
    }

    # ══════════════════════════════════════════════════════════════════════════════════════════
    # ⑧ 🆕 `S8` — STOREFRONT **CÔNG KHAI** (`WEB-002` · `D10`) — ĐO BẰNG **PHIÊN ẨN DANH**
    # ══════════════════════════════════════════════════════════════════════════════════════════
    # 🔑 **VI SAO PHAI DO BANG PHIEN AN DANH (khong dung `$jar`):** moi ca khac cua E2E nay chay bang
    # **cookie admin**; dung cookie do de kiem "trang cong khai" la **tu lui minh** — trang se `200` vi
    # DA DANG NHAP, dung thu ta can loai bo. 📌 Day la khac biet duy nhat giua *"xong"* va *"trong nhu xong"*
    # cua `Q6`/`D10`.
    $tepSpAnon = Join-Path $thuMucTam 'sanpham-anon.html'
    $maSpAnon = ([string](& $curl -s -o $tepSpAnon -w '%{http_code}' ($web + '/SanPham'))).Trim()
    $htmlSpAnon = GiaiMaHtml ([System.IO.File]::ReadAllText($tepSpAnon, [Text.Encoding]::UTF8))

    Kq 'S8-W1 🚨 KHÁCH CHƯA ĐĂNG NHẬP vào /SanPham => 200 (không bị đá về /Account/Login)' `
        (($maSpAnon -eq '200') -and ($htmlSpAnon -match '\[SANPHAM-MAN-HINH\]')) `
        ("HTTP " + $maSpAnon)

    $tepCtAnon = Join-Path $thuMucTam 'sanpham-chitiet-anon.html'
    $maCtAnon = ([string](& $curl -s -o $tepCtAnon -w '%{http_code}' ($web + '/SanPham/ChiTiet/k97e2e-ao-thun'))).Trim()
    $htmlCtAnon = GiaiMaHtml ([System.IO.File]::ReadAllText($tepCtAnon, [Text.Encoding]::UTF8))

    Kq 'S8-W2 🚨 KHÁCH CHƯA ĐĂNG NHẬP xem CHI TIẾT theo SLUG => 200 + đúng sản phẩm' `
        (($maCtAnon -eq '200') -and ($htmlCtAnon -match 'K97E2E Ao Thun') -and ($htmlCtAnon -match 'id="gia-thap-nhat"')) `
        ("HTTP " + $maCtAnon)

    # 🚨 **KHONG LO DU LIEU NOI BO** — do tren HTML THAT; hai gia tri duoi day deu **CO THAT** trong DB.
    $loMaNoiBo = $htmlCtAnon -match 'K97E2E-SP-01'
    $loGuid = $htmlCtAnon -match 'e0000000-0000-0000-0000-0000000000e8'
    $loGiaVon = $htmlCtAnon -match 'CostPrice'

    Kq 'S8-W3 🚨 HTML công khai KHÔNG lộ mã nội bộ / GUID / giá vốn' `
        ((-not $loMaNoiBo) -and (-not $loGuid) -and (-not $loGiaVon)) `
        ("maNoiBo=" + $loMaNoiBo + " guid=" + $loGuid + " giaVon=" + $loGiaVon)

    # ✅ CHIEU NGUOC (chong "trang luon 404 cho chac"): san pham DANG BAN phai HIEN gia niem yet.
    Kq 'S8-W3b 🚨 chiều ngược: trang chi tiết CÓ hiện giá niêm yết 100.000 (không phải trang rỗng)' `
        ($htmlCtAnon -match '100[,.]000') 'gia niem yet tu bang gia Active'

    $tepNgungBan = Join-Path $thuMucTam 'sanpham-ngungban.html'
    $maNgungBan = ([string](& $curl -s -o $tepNgungBan -w '%{http_code}' ($web + '/SanPham/ChiTiet/k97e2e-ngung-ban'))).Trim()

    Kq 'S8-W4 🚨 hàng ĐÃ NGỪNG BÁN => 404 (bộ lọc Published có tác dụng THẬT)' `
        ($maNgungBan -eq '404') ("HTTP " + $maNgungBan)

    # 🔑 URL CU theo SKU van phai `200` (`CAT-003` ADR-05) — neu khong thi moi link da chia se/index thanh 404
    # va `canonical` khong con duong don tin hieu ve slug.
    $tepSkuAnon = Join-Path $thuMucTam 'sanpham-sku-anon.html'
    $maSkuAnon = ([string](& $curl -s -o $tepSkuAnon -w '%{http_code}' ($web + '/SanPham/ChiTiet/K97E2E-SKU-P1'))).Trim()
    $htmlSkuAnon = GiaiMaHtml ([System.IO.File]::ReadAllText($tepSkuAnon, [Text.Encoding]::UTF8))

    Kq 'S8-W5 🚨 URL cũ theo SKU vẫn 200 + canonical trỏ về SLUG (ADR-05)' `
        (($maSkuAnon -eq '200') -and ($htmlSkuAnon -match 'rel="canonical" href="/SanPham/ChiTiet/k97e2e-ao-thun"')) `
        ("HTTP " + $maSkuAnon)

    $tepSitemap = Join-Path $thuMucTam 'sitemap-anon.xml'
    $maSitemap = ([string](& $curl -s -o $tepSitemap -w '%{http_code}' ($web + '/sitemap.xml'))).Trim()
    $xmlSitemap = [System.IO.File]::ReadAllText($tepSitemap, [Text.Encoding]::UTF8)

    Kq 'S8-W6 🚨 sitemap dùng SLUG của hàng ĐANG BÁN và KHÔNG chứa hàng ngừng bán' `
        (($maSitemap -eq '200') -and ($xmlSitemap -match 'k97e2e-ao-thun') -and ($xmlSitemap -notmatch 'k97e2e-ngung-ban')) `
        ("HTTP " + $maSitemap)

    # ══════════════════════════════════════════════════════════════════════════════════════════
    # ⑧b 🆕 `S12` — GIÁ VỐN: MÀN HÌNH NỘI BỘ MỞ ĐƯỢC · KHÔNG LỘ RA CÔNG KHAI (`PRC-001` BR-013)
    # ══════════════════════════════════════════════════════════════════════════════════════════
    # 🔒 **BỐN CÂU HỎI CHỈ HTML THẬT TRẢ LỜI ĐƯỢC:**
    #   ① `/GiaVon` có render **dữ liệu THẬT** từ DB không — 📌 `200` + neo **không** chứng minh điều đó: một
    #     view chỉ in tiêu đề vẫn `200`. Phải khẳng định **con số 777.777** (đã gieo ở bước ②) hiện ra.
    #   ② **MENU** có lối vào không — nếu không, màn hình **vô hình** với người dùng (đúng nợ `web-001` §81.2 #7).
    #   ③ 🚨 khách **ẨN DANH** có bị chặn không — 📌 nếu không, **cả thế giới** đọc được biên lợi nhuận của công ty.
    #   ④ 🚨 **HTML CÔNG KHAI** có chứa **giá trị giá vốn THẬT** không — đây là câu hỏi của BR-013, và nó
    #     **không** suy ra được từ ③: quyền đúng vẫn có thể rò qua DTO/danh mục/sitemap.
    # 📌 Đo **CẢ HAI CHIỀU**: admin `200` (②③) **và** ẩn danh `302` (③); giá vốn hiện trên trang nội bộ (①)
    # **và** không hiện trên trang công khai (④).
    $tepGiaVon = Join-Path $thuMucTam 'giavon-admin.html'
    $kqGiaVon = ([string](& $curl -s -b $jar -c $jar -o $tepGiaVon -w '%{http_code}' ($web + '/GiaVon'))).Trim()
    $htmlGiaVon = if (Test-Path $tepGiaVon) {
        GiaiMaHtml ([System.IO.File]::ReadAllText($tepGiaVon, [Text.Encoding]::UTF8))
    } else { '' }

    Kq 'S12-G1 /GiaVon (admin) => 200 + neo [GIAVON-MAN-HINH]' `
        (($kqGiaVon -eq '200') -and ($htmlGiaVon -match '\[GIAVON-MAN-HINH\]')) `
        ("HTTP " + $kqGiaVon)

    Kq 'S12-G2 🚨 /GiaVon HIỆN giá vốn THẬT 777.777 (không phải trang rỗng)' `
        ($htmlGiaVon -match '777[,.]777') 'con so gieo o buoc 2, doc tu PrcCostPrices'

    # ✅ **② LỐI VÀO TỪ MENU.** 📌 Đo trên **KHỐI MENU CỦA TRANG CHỦ** (`$khoiMenu`, lấy ở mục ⑤) — **KHÔNG**
    # đo trên HTML của `/GiaVon`: menu admin hiện chỉ render ở `Views/Home/Index.cshtml` (nợ `WEB-001`), nên
    # trang `/GiaVon` **không có** menu. 🔑 Đo sai trang ⇒ ca kiểm ĐỎ vì lý do SAI, rồi người ta "sửa" bằng cách
    # bỏ ca kiểm — đúng loại mất mát âm thầm mà `README-probe.md` cảnh báo.
    Kq 'S12-G3 MENU (trang chủ) có lối vào /GiaVon (màn hình không vô hình)' `
        ($khoiMenu -match '/GiaVon') ("khoi menu {0} ky tu" -f $khoiMenu.Length)

    # 🚨 **③ CHIỀU NGƯỢC — KHÁCH ẨN DANH.** 📌 Dùng **KHÔNG** cookie (`-b $jar` **cố ý** vắng mặt): dùng cookie
    # admin để kiểm "trang nội bộ có bị chặn không" là **tự lừa mình** — luôn `200`.
    $tepGiaVonAnon = Join-Path $thuMucTam 'giavon-anon.html'
    $kqGiaVonAnon = ([string](& $curl -s -o $tepGiaVonAnon -w '%{http_code}|%{redirect_url}' ($web + '/GiaVon'))).Trim()

    $phanAnon = $kqGiaVonAnon.Split('|')
    $maAnon = $phanAnon[0]
    $urlAnon = if ($phanAnon.Count -gt 1) { $phanAnon[1] } else { '' }

    Kq 'S12-G4 🚨 khách ẨN DANH vào /GiaVon => 302 về ĐĂNG NHẬP (không 200)' `
        (($maAnon -eq '302') -and ($urlAnon -match '/Account/Login')) `
        ("HTTP " + $maAnon + " · Location = " + $urlAnon)

    # 🚨 **④ BR-013 TRÊN HTML CÔNG KHAI THẬT.** 📌 `$htmlCtAnon` lấy từ `S8-W3` (trang chi tiết sản phẩm của
    # **chính SKU** đang có giá vốn 777.777) ⇒ nếu con số đó xuất hiện ở đây, giá vốn **đã lộ**.
    Kq 'S12-G5 🚨 HTML CÔNG KHAI không chứa giá vốn 777.777 (BR-013)' `
        (-not ($htmlCtAnon -match '777[,.]777')) 'do tren trang chi tiet san pham an danh'

    # ══════════════════════════════════════════════════════════════════════════════════════════
    # ⑧c 🆕 `S18` — MÀN HÌNH VẬN HÀNH: `/NganSach` (S13) + nút "Chạy đối soát ngay" (S15)
    # ══════════════════════════════════════════════════════════════════════════════════════════
    # 🔑 **VÌ SAO ĐO QUA HTML THẬT:** `S13`/`S15` đã có API + test nhưng trước `S18` **chưa có lối vào**
    # ⇒ *"người vận hành bấm được và dữ liệu thật đổi"* là câu hỏi **khác** hẳn *"API trả 200"*.
    $tepNganSach = Join-Path $thuMucTam 'ngansach-admin.html'
    $maNganSach = ([string](& $curl -s -b $jar -c $jar -o $tepNganSach -w '%{http_code}' ($web + '/NganSach'))).Trim()
    $htmlNganSach = if (Test-Path $tepNganSach) {
        GiaiMaHtml ([System.IO.File]::ReadAllText($tepNganSach, [Text.Encoding]::UTF8))
    } else { '' }

    Kq 'S18-N1 /NganSach (admin) => 200 + neo [NGANSACH-MAN-HINH]' `
        (($maNganSach -eq '200') -and ($htmlNganSach -match '\[NGANSACH-MAN-HINH\]')) ("HTTP " + $maNganSach)

    $maNganSachAnon = ([string](& $curl -s -o (Join-Path $thuMucTam 'ngansach-anon.html') -w '%{http_code}|%{redirect_url}' ($web + '/NganSach'))).Trim()
    $phanNsAnon = $maNganSachAnon.Split('|')
    $maNsAnon = $phanNsAnon[0]
    $urlNsAnon = if ($phanNsAnon.Count -gt 1) { $phanNsAnon[1] } else { '' }

    Kq 'S18-N2 🚨 khách ẨN DANH vào /NganSach => 302 về ĐĂNG NHẬP (không 200)' `
        (($maNsAnon -eq '302') -and ($urlNsAnon -match '/Account/Login')) ("HTTP " + $maNsAnon)

    # ── CẤP NGÂN SÁCH QUA FORM THẬT (token thật) ───────────────────────────────────────────────
    $mTokenNs = [regex]::Match($htmlNganSach, 'name="__RequestVerificationToken"[^>]*value="(?<t>[^"]+)"')

    if (-not $mTokenNs.Success) {
        Kq 'S18-N3 có token chống giả mạo trên /NganSach' $false 'KHONG co token ⇒ khong POST duoc'
        Kq 'S18-N4 🚨 POST đặt ngân sách => hiện thông báo THÀNH CÔNG (đi qua app service)' $false 'bo qua vi thieu token'
    }
    else {
        Kq 'S18-N3 có token chống giả mạo trên /NganSach' $true 'token that tu trang'

        $maDatNs = ([string](& $curl -s -b $jar -c $jar -L -o (Join-Path $thuMucTam 'ngansach-dat.html') -w '%{http_code}' `
            --data-urlencode ("__RequestVerificationToken=" + $mTokenNs.Groups['t'].Value) `
            --data-urlencode 'warehouseId=e0000000-0000-0000-0000-0000000000e6' `
            --data-urlencode 'sku=K97E2E-SKU-P1' `
            --data-urlencode 'channelCode=web' `
            --data-urlencode 'soLuong=10' `
            ($web + '/NganSach/Dat'))).Trim()

        $htmlDatNs = if (Test-Path (Join-Path $thuMucTam 'ngansach-dat.html')) {
            GiaiMaHtml ([System.IO.File]::ReadAllText((Join-Path $thuMucTam 'ngansach-dat.html'), [Text.Encoding]::UTF8))
        } else { '' }

        Kq 'S18-N4 🚨 POST đặt ngân sách => thông báo THÀNH CÔNG + ATP 10 trên trang' `
            (($maDatNs -eq '200') -and ($htmlDatNs -match 'Đã đặt ngân sách') -and ($htmlDatNs -match 'K97E2E-SKU-P1')) `
            ("HTTP " + $maDatNs)
    }

    # ── NÚT "CHẠY ĐỐI SOÁT NGAY" TRÊN TRANG VẬN HÀNH ────────────────────────────────────────────
    $tepDsTt = Join-Path $thuMucTam 'doisoat-tt-admin.html'
    $maDsTt = ([string](& $curl -s -b $jar -c $jar -o $tepDsTt -w '%{http_code}' ($web + '/DoiSoatThanhToan'))).Trim()
    $htmlDsTt = if (Test-Path $tepDsTt) {
        GiaiMaHtml ([System.IO.File]::ReadAllText($tepDsTt, [Text.Encoding]::UTF8))
    } else { '' }

    Kq 'S18-N5 /DoiSoatThanhToan có nút "Chạy đối soát ngay" (lối vào của S15)' `
        (($maDsTt -eq '200') -and ($htmlDsTt -match 'Chạy đối soát ngay')) ("HTTP " + $maDsTt)

    # ══════════════════════════════════════════════════════════════════════════════════════════
    # ⑧d 🆕 `S14` PHẦN E — MÀN HÌNH PHIẾU TRẢ HÀNG (RMA): HTTP THẬT + DB THẬT
    # ══════════════════════════════════════════════════════════════════════════════════════════
    # 🔑 **VÌ SAO ĐO QUA HTML + DB (không tin unit test):** `IOrderReturnAppService` đã có từ `S14B` và
    # chứng từ kho từ `S14C`, nhưng **chưa có màn hình nào gọi nó** ⇒ *"người vận hành bấm được và trạng
    # thái phiếu đổi THẬT"* chỉ HTTP + DB trả lời được. 📌 `200` một mình **không** chứng minh gì: phải
    # khẳng định **neo**, **mã lỗi khi guard chặn**, và **cột `Status` trong `OrdReturns`**.
    #
    # 🚨 **DỮ LIỆU PROBE TẠO TRỰC TIẾP BẰNG SQL** (không qua API tạo phiếu) ⇒ ca kiểm đo **đúng** đường
    # duyệt qua HTML, không phụ thuộc đường tạo phiếu. GUID nằm trong khối `e0000000-…` ⇒ `kiem-db.ps1`
    # nhóm ⑥ (tự quét PK uuid) sẽ **bắt** nếu còn sót. 📌 `ReturnNumber` bắt đầu `K97E2E-RT-` để tiền đề
    # đầu phiên (`OrdOrders.Number like 'K97E2E-%'`) cũng bắt được rác của lượt chạy trước.
    $idDonTra = 'e0000000-0000-0000-0000-0000000000f9'
    $idDongDonTra = 'e0000000-0000-0000-0000-0000000000fa'
    $idPhieuTra = 'e0000000-0000-0000-0000-0000000000fd'
    $idDongTra = 'e0000000-0000-0000-0000-0000000000fe'

    # ⚠️ Dọn TRƯỚC (phòng lượt chạy trước bị kill giữa đường): thứ tự **lần hoàn/history/lines → phiếu → đơn**;
    # 🔒 `OrdRefunds` và `OrdReturnHistory` có FK `ON DELETE RESTRICT` tới `OrdReturns` ⇒ xoá phiếu trước sẽ **vi phạm FK**.
    Invoke-Psql -Sql @'
delete from "OrdRefunds" where "ReturnId" = 'e0000000-0000-0000-0000-0000000000fd';
delete from "OrdReturnHistory" where "ReturnId" = 'e0000000-0000-0000-0000-0000000000fd';
delete from "OrdReturnLines" where "ReturnId" = 'e0000000-0000-0000-0000-0000000000fd';
'@ | Out-Null

    Invoke-Psql -Sql @'
delete from "OrdReturns" where "Id" = 'e0000000-0000-0000-0000-0000000000fd';
'@ | Out-Null

    Invoke-Psql -Sql @'
delete from "OrdOrders" where "Id" = 'e0000000-0000-0000-0000-0000000000f9';
'@ | Out-Null

    DonKhoPhieuTra

    # ── TIỀN ĐỀ: đơn `Delivered` + dòng đơn (đã giữ chỗ trả) + phiếu `Requested` ─────────────────
    # 🔑 Trục kết thúc của đơn PHẢI là `ReturnRequested (1)` và `ClosureVersion = 1`: `DuyetAsync` đi qua
    # `Order.ChuyenKetThuc` (máy trạng thái `SAL-003`) — 📌 nếu đặt `Open` thì ca `S14-E4` sẽ ĐỎ **vì tiền
    # đề sai**, không phải vì sản phẩm hỏng.
    TiemVaoDb -Sql @'
insert into "OrdOrders" ("Id","TenantId","Number","ChannelCode","CustomerId","Status","PaymentStatus","Currency","Subtotal","DiscountTotal","TaxTotal","ShippingTotal","GrandTotal","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted","FulfillmentStatus","FulfillmentVersion","PaymentVersion","ReconciliationStatus","ReconciliationVersion","ReturnStatus","ClosureVersion","IsCancelled","RowVersion")
values ('e0000000-0000-0000-0000-0000000000f9',null,'K97E2E-RT-DON','web',null,4,2,'VND',250000,0,0,0,250000,'{}','k97e2ertdon',now(),false,5,1,0,0,0,1,1,false,0);
'@ -KiemSql @'
select count(*)::text from "OrdOrders" where "Id" = 'e0000000-0000-0000-0000-0000000000f9' and "ReturnStatus" = 1;
'@ -SoDongMongDoi 1 | Out-Null

    TiemVaoDb -Sql @'
insert into "OrdOrderLines" ("Id","TenantId","OrderId","Sku","Quantity","UnitPrice","DiscountAmount","TaxAmount","CreationTime","IsDeleted","ReturnedQuantity")
values ('e0000000-0000-0000-0000-0000000000fa',null,'e0000000-0000-0000-0000-0000000000f9','K97E2E-SKU-RT',2,125000,0,0,now(),false,2);
'@ -KiemSql @'
select count(*)::text from "OrdOrderLines" where "Id" = 'e0000000-0000-0000-0000-0000000000fa' and "ReturnedQuantity" = 2;
'@ -SoDongMongDoi 1 | Out-Null

    TiemVaoDb -Sql @'
insert into "OrdReturns" ("Id","TenantId","OrderId","ReturnNumber","ChannelCode","Status","GoodsStatus","ReasonCode","ReasonText","WarehouseId","RefundMethod","RefundedAmount","RefundCurrency","RequestedByActorType","RequestedByActorId","IdempotencyKey","PayloadHash","Version","CorrelationId","ReceivedAtUtc","ClosedAtUtc","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted","RefundStatus")
values ('e0000000-0000-0000-0000-0000000000fd',null,'e0000000-0000-0000-0000-0000000000f9','K97E2E-RT-001','web',0,0,'KHONG_HOP','K97E2E probe RMA','e0000000-0000-0000-0000-0000000000e6',2,0,'VND','Staff',null,'K97E2E-RT-1','aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa',0,'',null,null,'{}','k97e2ert',now(),false,1);
'@ -KiemSql @'
select count(*)::text from "OrdReturns" where "Id" = 'e0000000-0000-0000-0000-0000000000fd' and "Status" = 0;
'@ -SoDongMongDoi 1 | Out-Null

    TiemVaoDb -Sql @'
insert into "OrdReturnLines" ("Id","TenantId","ReturnId","OrderLineId","Sku","Quantity","ReceivedQuantity","Disposition","UnitPriceSnapshot","DiscountAmountSnapshot","TaxAmountSnapshot","RefundAmount","LedgerEntryId","CreationTime","IsDeleted","OrderLineQuantitySnapshot","ReturnedBeforeQuantity","OrderDiscountAllocatedSnapshot","OrderTaxAllocatedSnapshot")
values ('e0000000-0000-0000-0000-0000000000fe',null,'e0000000-0000-0000-0000-0000000000fd','e0000000-0000-0000-0000-0000000000fa','K97E2E-SKU-RT',2,0,0,125000,0,0,250000,null,now(),false,2,0,0,0);
'@ -KiemSql @'
select count(*)::text from "OrdReturnLines" where "Id" = 'e0000000-0000-0000-0000-0000000000fe';
'@ -SoDongMongDoi 1 | Out-Null

    # ── ① GET /TraHang (admin) ⇒ 200 + NEO + HAI form của trạng thái `Requested` ─────────────────
    $tepTraHang = Join-Path $thuMucTam 'trahang-admin.html'
    $maTraHang = ([string](& $curl -s -b $jar -c $jar -o $tepTraHang -w '%{http_code}' ($web + '/TraHang'))).Trim()
    $htmlTraHang = if (Test-Path $tepTraHang) {
        GiaiMaHtml ([System.IO.File]::ReadAllText($tepTraHang, [Text.Encoding]::UTF8))
    } else { '' }

    Kq 'S14-E1 /TraHang (admin) => 200 + neo [TRAHANG-MAN-HINH]' `
        (($maTraHang -eq '200') -and ($htmlTraHang -match '\[TRAHANG-MAN-HINH\]')) ("HTTP " + $maTraHang)

    # 🔑 Đọc **DỮ LIỆU THẬT** từ DB: mã phiếu + SỐ ĐƠN (đi qua `IDonHangAppService`, không phải GUID) ⇒
    # chứng minh danh sách đọc `OrdReturns` + join số đơn, chứ không render trang rỗng.
    Kq 'S14-E2 danh sách HIỆN phiếu + SỐ ĐƠN thật (đọc từ DB, không phải trang rỗng)' `
        (($htmlTraHang -match 'K97E2E-RT-001') -and ($htmlTraHang -match 'K97E2E-RT-DON')) `
        'ma phieu + so don deu co'

    # 🚨 **HAI TRỤC PHẢI HIỆN RIÊNG** (`Status` và `GoodsStatus`) — gộp một cột là mất đúng trạng thái
    # *"đã duyệt nhưng hàng chưa về"* (lý do tồn tại của `OrderReturn`).
    Kq 'S14-E3 HIỆN HAI TRỤC riêng: Status = Requested · Hàng = Awaiting' `
        (($htmlTraHang -match '>Requested<') -and ($htmlTraHang -match 'Awaiting')) `
        'hai truc doc lap'

    # 📌 Ở `Requested` chỉ có form Duyệt / Từ chối / Huỷ — **KHÔNG** có form Nhận hàng, **KHÔNG** có form hoàn tay (hàng chưa về).
    # 🔒 Ca này là **chiều ngược**: form hiện sớm thì người dùng bấm vào sẽ nhận `Sales:0010`. Chiều xuôi của form hoàn tay: `S14-E26`.
    Kq 'S14-E4 trạng thái Requested: có form Từ chối (lyDo), CHƯA có form hoàn tay (soTien) và form Nhận hàng (xuLy)' `
        (($htmlTraHang -match 'name="lyDo"') -and (-not ($htmlTraHang -match 'name="soTien"')) -and (-not ($htmlTraHang -match 'name="xuLy"'))) `
        'an nut theo trang thai'

    $mTokenTra = [regex]::Match($htmlTraHang, 'name="__RequestVerificationToken"[^>]*value="(?<t>[^"]+)"')

    if (-not $mTokenTra.Success) {
        Kq 'S14-E5 có token chống giả mạo trên /TraHang' $false 'KHONG co token ⇒ khong POST duoc'
        Kq 'S14-E6 POST duyệt => DB OrdReturns.Status = 1' $false 'bo qua vi thieu token'
        Kq 'S14-E7 máy trạng thái đơn: ReturnStatus = 2 · ClosureVersion = 2' $false 'bo qua vi thieu token'
        Kq 'S14-E8 POST duyệt LẦN HAI => hiện mã eCommerce:Sales:0010 (không 500)' $false 'bo qua vi thieu token'
        Kq 'S14-E9 🚨 guard KHÔNG nuốt: DB vẫn 1|1 sau lần duyệt thứ hai' $false 'bo qua vi thieu token'
        Kq 'S14-E10 sau duyệt: form Nhận hàng hiện đủ 3 cách xử lý' $false 'bo qua vi thieu token'
        Kq 'S14-E11 POST nhận hàng => DB dòng trả đổi thật' $false 'bo qua vi thieu token'
        Kq 'S14-E12 🚨 hàng CHƯA về đủ: đơn PartiallyReturned (6|3|4)' $false 'bo qua vi thieu token'
        Kq 'S14-E21 trang chi tiết đơn in `PartiallyReturned` dạng chuỗi' $false 'bo qua vi thieu token'
        Kq 'S14-E22 nhận NỐT phần còn lại => phiếu Received · đơn Returned' $false 'bo qua vi thieu token'
        Kq 'S14-E23 đợt 1 ghi sổ CustomerReturn + DamagedIn' $false 'bo qua vi thieu token'
        Kq 'S14-E24 đợt 2 ghi sổ CustomerReturn + DamagedIn' $false 'bo qua vi thieu token'
        Kq 'S14-E25 sau hai đợt: OnHand = 2 · Damaged = 2' $false 'bo qua vi thieu token'
        Kq 'S14-E26 hàng về đủ: form hoàn tay có ô chứng từ + attemptNo, có nút Chốt tiền hoàn' $false 'bo qua vi thieu token'
        Kq 'S14-E27 POST hoàn tay có chứng từ => đúng một dòng OrdRefunds' $false 'bo qua vi thieu token'
    }
    else {
        Kq 'S14-E5 có token chống giả mạo trên /TraHang' $true 'token that tu trang'
        $tokenTra = $mTokenTra.Groups['t'].Value

        # ── ② POST DUYỆT QUA FORM THẬT ⇒ 200 sau redirect + DB ĐỔI THẬT ─────────────────────────
        $tepDuyet = Join-Path $thuMucTam 'trahang-duyet.html'
        $maDuyet = ([string](& $curl -s -b $jar -c $jar -L -o $tepDuyet -w '%{http_code}' `
            --data-urlencode ("__RequestVerificationToken=" + $tokenTra) `
            --data-urlencode ("id=" + $idPhieuTra) `
            --data-urlencode ("donId=" + $idDonTra) `
            ($web + '/TraHang/Duyet'))).Trim()

        $htmlDuyet = if (Test-Path $tepDuyet) {
            GiaiMaHtml ([System.IO.File]::ReadAllText($tepDuyet, [Text.Encoding]::UTF8))
        } else { '' }

        # 🔒 ĐO BẰNG DB, KHÔNG TIN HTML: `200` + thông báo chỉ chứng minh **trang chạy**.
        $statusPhieu = (@(Invoke-Psql -Sql @'
select "Status"::text || '|' || "Version"::text from "OrdReturns" where "Id" = 'e0000000-0000-0000-0000-0000000000fd';
'@) -join '').Trim()

        Kq 'S14-E6 POST duyệt => DB OrdReturns.Status = 1 · Version = 1' `
            (($maDuyet -eq '200') -and ($htmlDuyet -match 'Đã DUYỆT phiếu K97E2E-RT-001') -and ($statusPhieu -eq '1|1')) `
            ("HTTP " + $maDuyet + " · Status|Version = " + $statusPhieu + " (mong doi 1|1)")

        # 🔑 **ĐO MÁY TRẠNG THÁI ĐƠN** — nếu `DuyetAsync` chỉ đổi phiếu mà không đi qua `Order.ChuyenKetThuc`
        # thì `ReturnStatus`/`ClosureVersion` sẽ đứng yên ⇒ ca này ĐỎ (đúng thứ `SAL-003` muốn khoá).
        $trucDon = (@(Invoke-Psql -Sql @'
select "ReturnStatus"::text || '|' || "ClosureVersion"::text from "OrdOrders" where "Id" = 'e0000000-0000-0000-0000-0000000000f9';
'@) -join '').Trim()

        Kq 'S14-E7 máy trạng thái đơn: ReturnStatus = 2 (ReturnApproved) · ClosureVersion = 2' `
            ($trucDon -eq '2|2') ("ReturnStatus|ClosureVersion = " + $trucDon + " (mong doi 2|2)")

        # ── ③ CHIỀU NGƯỢC: DUYỆT LẦN HAI ⇒ HIỆN ĐÚNG MÃ, KHÔNG 500, KHÔNG GHI THÊM ──────────────
        # 🚨 Đây là ca chứng minh **controller bắt `BusinessException`** (yêu cầu của `S14E`): cùng một POST
        # lần hai ⇒ `OrderReturn.Duyet` ném `Sales:0010`; nếu controller **nuốt** thì status/version vẫn đổi,
        # nếu để rơi thì `500`. 🔒 Ta khẳng định **cả hai**: HTML có mã, DB **không đổi**.
        $tepDuyet2 = Join-Path $thuMucTam 'trahang-duyet-2.html'
        $maDuyet2 = ([string](& $curl -s -b $jar -c $jar -L -o $tepDuyet2 -w '%{http_code}' `
            --data-urlencode ("__RequestVerificationToken=" + $tokenTra) `
            --data-urlencode ("id=" + $idPhieuTra) `
            --data-urlencode ("donId=" + $idDonTra) `
            ($web + '/TraHang/Duyet'))).Trim()

        $htmlDuyet2 = if (Test-Path $tepDuyet2) {
            GiaiMaHtml ([System.IO.File]::ReadAllText($tepDuyet2, [Text.Encoding]::UTF8))
        } else { '' }

        Kq 'S14-E8 POST duyệt LẦN HAI => hiện mã eCommerce:Sales:0010 (không 500)' `
            (($maDuyet2 -eq '200') -and ($htmlDuyet2 -match 'eCommerce:Sales:0010')) `
            ("HTTP " + $maDuyet2)

        $statusPhieu2 = (@(Invoke-Psql -Sql @'
select "Status"::text || '|' || "Version"::text from "OrdReturns" where "Id" = 'e0000000-0000-0000-0000-0000000000fd';
'@) -join '').Trim()

        Kq 'S14-E9 🚨 guard KHÔNG nuốt: DB vẫn 1|1 sau lần duyệt thứ hai' `
            ($statusPhieu2 -eq '1|1') ("Status|Version = " + $statusPhieu2 + " (mong doi 1|1)")

        # ── ④ SAU DUYỆT: form NHẬN HÀNG phải xuất hiện (đúng trạng thái) ─────────────────────────
        $trangSauDuyet = TaiTrang -DuongDan ("/TraHang?donId=" + $idDonTra) -TepLuu (Join-Path $thuMucTam 'trahang-sau-duyet.html')
        $htmlSauDuyet = GiaiMaHtml $trangSauDuyet.Html

        Kq 'S14-E10 sau duyệt: form Nhận hàng hiện đủ 3 cách xử lý (Restock/Damaged/ReturnToSupplier)' `
            (($trangSauDuyet.Ma -eq '200') -and ($htmlSauDuyet -match 'name="dongTraId"') -and ($htmlSauDuyet -match 'name="xuLy"') -and ($htmlSauDuyet -match 'value="Restock"') -and ($htmlSauDuyet -match 'value="Damaged"') -and ($htmlSauDuyet -match 'value="ReturnToSupplier"')) `
            ("HTTP " + $trangSauDuyet.Ma)

        # ── ⑤ POST NHẬN HÀNG QUA FORM THẬT (đường GHI thứ hai) ────────────────────────────────
        # 🔒 Chọn `Damaged` + nhận **1/2** — hai lý do CÓ Ý:
        #   ① `Damaged` **CÓ** vào sổ kho (`W30-2c`, `D-132`): mỗi đợt một chứng từ `TH-{phiếu}-{đợt}-L` với cặp
        #      `CustomerReturn` + `DamagedIn` ⇒ `OnHand` và `Damaged` cùng tăng (đo ở `S14-E23…E25`);
        #   ② nhận **một phần** ⇒ khẳng định `GoodsStatus = PartiallyReceived (1)` và đơn **KHÔNG** sang
        #      `Returned` — bất biến *"hàng chưa về đủ thì chưa phải đã trả"*; 🆕 `S14H`: đơn sang
        #      `PartiallyReturned (6)` (không phải đứng yên ở `ReturnApproved`).
        # 📌 Ca này cũng là phép đo **binding danh sách lặp** (`dongTraId`/`soLuongNhan`/`xuLy`) — 🔑 nếu
        # binder ghép lệch thứ tự thì DB sẽ cho `ReceivedQuantity`/`Disposition` sai và ca này ĐỎ.
        # 📌 `receiptRevision` là số đợt (thiếu ⇒ `Sales:0010`); `soLuongNhan` là số **luỹ kế**.
        $tienDeKho = (@(Invoke-Psql -Sql @'
select (select count(*) from "InvWarehouses" where "Id" = 'e0000000-0000-0000-0000-0000000000e6' and "IsActive" and not "IsDeleted")::text
    || '|' || (select count(*) from "InvStockLedger" where "Sku" = 'K97E2E-SKU-RT')::text
    || '|' || (select count(*) from "InvStockDocuments" where "Number" like 'TH-K97E2E-RT-001-%')::text;
'@) -join '').Trim()

        if ($tienDeKho -ne '1|0|0') {
            throw ("TIEN DE (S14-E11): kho probe hoat dong|but toan cu|chung tu cu = {0} (mong doi 1|0|0)." -f $tienDeKho)
        }

        $tepNhan = Join-Path $thuMucTam 'trahang-nhan-hang.html'
        $maNhan = ([string](& $curl -s -b $jar -c $jar -L -o $tepNhan -w '%{http_code}' `
            --data-urlencode ("__RequestVerificationToken=" + $tokenTra) `
            --data-urlencode ("id=" + $idPhieuTra) `
            --data-urlencode ("donId=" + $idDonTra) `
            --data-urlencode 'receiptRevision=1' `
            --data-urlencode ("dongTraId=" + $idDongTra) `
            --data-urlencode 'soLuongNhan=1' `
            --data-urlencode 'xuLy=Damaged' `
            ($web + '/TraHang/NhanHang'))).Trim()

        $htmlNhan = if (Test-Path $tepNhan) {
            GiaiMaHtml ([System.IO.File]::ReadAllText($tepNhan, [Text.Encoding]::UTF8))
        } else { '' }

        $dongTraSau = (@(Invoke-Psql -Sql @'
select "ReceivedQuantity"::text || '|' || "Disposition"::text from "OrdReturnLines" where "Id" = 'e0000000-0000-0000-0000-0000000000fe';
'@) -join '').Trim()

        Kq 'S14-E11 POST nhận hàng => DB dòng trả: ReceivedQuantity = 1 · Disposition = 2 (Damaged)' `
            (($maNhan -eq '200') -and ($htmlNhan -match 'Đã NHẬN HÀNG phiếu K97E2E-RT-001') -and ($dongTraSau -eq '1|2')) `
            ("HTTP " + $maNhan + " · ReceivedQuantity|Disposition = " + $dongTraSau + " (mong doi 1|2)")

        $butToanDot1 = ButToanChungTu -So 'TH-K97E2E-RT-001-1-L'

        Kq 'S14-E23 đợt 1: chứng từ TH-…-1-L có đúng một CustomerReturn (4) + một DamagedIn (13), mỗi bút 1, cùng dòng' `
            ($butToanDot1 -eq '4:1,13:1|1') ("but toan|so dong = " + $butToanDot1 + " (mong doi 4:1,13:1|1)")

        $sauNhanMotPhan = (@(Invoke-Psql -Sql @'
select "Status"::text || '|' || "GoodsStatus"::text from "OrdReturns" where "Id" = 'e0000000-0000-0000-0000-0000000000fd';
'@) -join '').Trim()

        # 🆕 `S14H` — đo **BA cột** của đơn: `ReturnStatus` (trục kết thúc), `ClosureVersion` (bộ đếm trục)
        # và `Status` (giá trị SUY RA). 📌 Đo cả `Status` là có chủ ý: nó phải **VẪN = 4 (`Completed`)** —
        # đó là bằng chứng `PartiallyReturned` **không** sinh thêm `OrderStatus` tổng thể.
        $donSauNhanMotPhan = (@(Invoke-Psql -Sql @'
select "ReturnStatus"::text || '|' || "ClosureVersion"::text || '|' || "Status"::text from "OrdOrders" where "Id" = 'e0000000-0000-0000-0000-0000000000f9';
'@) -join '').Trim()

        Kq 'S14-E12 🚨 hàng CHƯA về đủ: phiếu Approved|PartiallyReceived · đơn PartiallyReturned (6|3|4)' `
            (($sauNhanMotPhan -eq '1|1') -and ($donSauNhanMotPhan -eq '6|3|4')) `
            ("Status|Goods = " + $sauNhanMotPhan + " (mong doi 1|1) · don ReturnStatus|ClosureVersion|Status = " + $donSauNhanMotPhan + " (6|3|4)")

        # ── ⑤b 🆕 `S14H` — TRẢ MỘT PHẦN: UI IN CHUỖI + NHẬN NỐT ⇒ `Returned` ──────────────────────
        # 🔑 Đo **HTML thật** của trang chi tiết đơn: giá trị mới phải hiện dạng **CHUỖI** `PartiallyReturned`
        # (không phải số `6`) ⇒ client/người vận hành đọc được, không phải tra bảng mã.
        $htmlDonTraMotPhan = GiaiMaHtml (TaiTrang -DuongDan ('/DonHang/ChiTiet/' + $idDonTra) `
            -TepLuu (Join-Path $thuMucTam 'donhang-chitiet-s14h.html')).Html

        Kq 'S14-E21 🆕 trang chi tiết đơn in `PartiallyReturned` dạng CHUỖI (không phải số 6)' `
            ($htmlDonTraMotPhan -match 'PartiallyReturned') 'ten gia tri, khong phai so'

        # 🔒 Nhận **nốt** phần còn lại qua **form thật**: đợt 2, `soLuongNhan=2` là số **luỹ kế** ⇒ kho chỉ nhập phần
        # tăng thêm (1). Vẫn `Damaged`: cách xử lý của dòng đã nhận là cố định.
        $tepNhanNot = Join-Path $thuMucTam 'trahang-nhan-not.html'
        $maNhanNot = ([string](& $curl -s -b $jar -c $jar -L -o $tepNhanNot -w '%{http_code}' `
            --data-urlencode ("__RequestVerificationToken=" + $tokenTra) `
            --data-urlencode ("id=" + $idPhieuTra) `
            --data-urlencode ("donId=" + $idDonTra) `
            --data-urlencode 'receiptRevision=2' `
            --data-urlencode ("dongTraId=" + $idDongTra) `
            --data-urlencode 'soLuongNhan=2' `
            --data-urlencode 'xuLy=Damaged' `
            ($web + '/TraHang/NhanHang'))).Trim()

        $htmlNhanNot = if (Test-Path $tepNhanNot) {
            GiaiMaHtml ([System.IO.File]::ReadAllText($tepNhanNot, [Text.Encoding]::UTF8))
        } else { '' }

        $phieuSauNhanNot = (@(Invoke-Psql -Sql @'
select "Status"::text || '|' || "GoodsStatus"::text from "OrdReturns" where "Id" = 'e0000000-0000-0000-0000-0000000000fd';
'@) -join '').Trim()

        $donSauNhanNot = (@(Invoke-Psql -Sql @'
select "ReturnStatus"::text || '|' || "ClosureVersion"::text || '|' || "Status"::text from "OrdOrders" where "Id" = 'e0000000-0000-0000-0000-0000000000f9';
'@) -join '').Trim()

        Kq 'S14-E22 🆕 nhận NỐT phần còn lại => phiếu Received (4|2) VA đơn Returned (4|4|6)' `
            (($maNhanNot -eq '200') -and ($htmlNhanNot -match 'Đã NHẬN HÀNG phiếu K97E2E-RT-001') -and ($phieuSauNhanNot -eq '4|2') -and ($donSauNhanNot -eq '4|4|6')) `
            ("HTTP " + $maNhanNot + " · Status|Goods = " + $phieuSauNhanNot + " (4|2) · don ReturnStatus|ClosureVersion|Status = " + $donSauNhanNot + " (4|4|6)")

        $butToanDot2 = ButToanChungTu -So 'TH-K97E2E-RT-001-2-L'

        Kq 'S14-E24 đợt 2: chứng từ TH-…-2-L có đúng một CustomerReturn (4) + một DamagedIn (13), mỗi bút 1, cùng dòng' `
            ($butToanDot2 -eq '4:1,13:1|1') ("but toan|so dong = " + $butToanDot2 + " (mong doi 4:1,13:1|1)")

        # Một dòng tồn duy nhất, và sổ cái của SKU probe chỉ có 4 bút toán (không có bút thừa ngoài hai chứng từ trên).
        $tonSauHaiDot = (@(Invoke-Psql -Sql @'
select count(*)::text || '|' || coalesce(trim_scale(sum("OnHand"))::text, '') || '|' || coalesce(trim_scale(sum("Damaged"))::text, '')
    || '|' || (select count(*) from "InvStockLedger" where "Sku" = 'K97E2E-SKU-RT')::text
from "InvItems" where "Sku" = 'K97E2E-SKU-RT' and "WarehouseId" = 'e0000000-0000-0000-0000-0000000000e6';
'@) -join '').Trim()

        Kq 'S14-E25 sau hai đợt: InvItems OnHand = 2 · Damaged = 2 (hàng lỗi vào kho nhưng không bán được)' `
            ($tonSauHaiDot -eq '1|2|2|4') ("dong ton|OnHand|Damaged|but toan = " + $tonSauHaiDot + " (mong doi 1|2|2|4)")

        # ── ⑤c `W30-2e` — HOÀN TAY CÓ CHỨNG TỪ: form hiện khi hàng về đủ, POST thật ghi đúng một lần hoàn ──────
        # 🔑 Đo trên trang trả về sau đợt nhận cuối (`$htmlNhanNot`, đã lọc theo đơn probe): phiếu `Received`, tiền còn `Pending`.
        Kq 'S14-E26 hàng về đủ: form hoàn tay có ô chứng từ + attemptNo = 1, có nút Chốt tiền hoàn' `
            (($htmlNhanNot -match 'name="soTien"') -and ($htmlNhanNot -match 'name="chungTu"') -and ($htmlNhanNot -match 'name="attemptNo" value="1"') -and ($htmlNhanNot -match ('nut-hoan-tien-' + $idPhieuTra)) -and ($htmlNhanNot -match ('nut-chot-tien-' + $idPhieuTra))) `
            'form hien khi hoan duoc'

        # 📌 250000 = `RefundAmount` của dòng trả gieo ở trên (2 × 125000) ⇒ hoàn đủ. Đơn probe không có giao dịch đã thu nên
        # chỉ có trần phiếu, không ghi gì sang `PaymentHub`.
        $tepHoan = Join-Path $thuMucTam 'trahang-hoan-tien.html'
        $maHoan = ([string](& $curl -s -b $jar -c $jar -L -o $tepHoan -w '%{http_code}' `
            --data-urlencode ("__RequestVerificationToken=" + $tokenTra) `
            --data-urlencode ("id=" + $idPhieuTra) `
            --data-urlencode ("donId=" + $idDonTra) `
            --data-urlencode 'soTien=250000' `
            --data-urlencode 'chungTu=K97E2E-UNC' `
            --data-urlencode 'attemptNo=1' `
            ($web + '/TraHang/GhiNhanHoanTien'))).Trim()

        $htmlHoan = if (Test-Path $tepHoan) {
            GiaiMaHtml ([System.IO.File]::ReadAllText($tepHoan, [Text.Encoding]::UTF8))
        } else { '' }

        $lanHoanSau = (@(Invoke-Psql -Sql @'
select count(*)::text || '|' || coalesce(max("AttemptNo")::text, '') || '|' || coalesce(trim_scale(sum("Amount"))::text, '')
    || '|' || coalesce(max("Method")::text, '') || '|' || coalesce(max("Status")::text, '') || '|' || coalesce(max("EvidenceReference"), '')
from "OrdRefunds" where "ReturnId" = 'e0000000-0000-0000-0000-0000000000fd';
'@) -join '').Trim()

        $tienPhieuSau = (@(Invoke-Psql -Sql @'
select "RefundStatus"::text || '|' || trim_scale("RefundedAmount")::text from "OrdReturns" where "Id" = 'e0000000-0000-0000-0000-0000000000fd';
'@) -join '').Trim()

        Kq 'S14-E27 POST hoàn tay có chứng từ => đúng một dòng OrdRefunds (Manual, Succeeded) · phiếu Succeeded 250000' `
            (($maHoan -eq '200') -and ($htmlHoan -match 'Đã GHI NHẬN hoàn tiền phiếu K97E2E-RT-001') -and ($lanHoanSau -eq '1|1|250000|1|1|K97E2E-UNC') -and ($tienPhieuSau -eq '3|250000')) `
            ("HTTP " + $maHoan + " · so dong|lan|tien|cach|trang thai|chung tu = " + $lanHoanSau + " (mong doi 1|1|250000|1|1|K97E2E-UNC) · RefundStatus|Refunded = " + $tienPhieuSau + " (3|250000)")
    }

    # ── ⑤ LỐI VÀO TỪ TRANG ĐƠN + MỤC MENU (màn hình không vô hình) ──────────────────────────────
    # 🔑 `Url.Action` sinh link ở **HTML thật**: đó là bằng chứng *"bấm được từ trang đơn"*, khác hẳn
    # *"trong mã có chuỗi /TraHang"*. ⚠️ Đơn `e2` đã gieo ở bước ② và có sẵn trang chi tiết.
    $idDonUiTra = 'e0000000-0000-0000-0000-0000000000e2'
    $htmlDonCoLink = GiaiMaHtml (TaiTrang -DuongDan ('/DonHang/ChiTiet/' + $idDonUiTra) -TepLuu (Join-Path $thuMucTam 'donhang-chitiet-s14.html')).Html

    Kq 'S14-E13 trang chi tiết đơn có LỐI VÀO /TraHang?donId=<đơn> (Url.Action, không href cứng)' `
        ($htmlDonCoLink -match ('/TraHang\?donId=' + $idDonUiTra)) 'link sinh tu Url.Action'

    Kq 'S14-E14 MENU (trang chủ) có mục /TraHang (màn hình không vô hình)' `
        ($khoiMenu -match '/TraHang') ("khoi menu {0} ky tu" -f $khoiMenu.Length)

    # ══════════════════════════════════════════════════════════════════════════════════════════
    # ⑧e 🆕 `S14G` — NÚT HUỶ PHIẾU TRẢ: HTTP THẬT ⇒ DB (Status = 3 + TRẢ LẠI CHỖ ĐÃ GIỮ)
    # ══════════════════════════════════════════════════════════════════════════════════════════
    # 🔑 **VÌ SAO PHẢI CÓ CA RIÊNG:** `HuyAsync` đã có trong hợp đồng từ `S14B` nhưng **không có lối vào**
    # (nợ `SAL-006` §32.5 #3) ⇒ chỉ HTTP + DB trả lời được *"người vận hành bấm được và trạng thái đổi THẬT"*.
    # 📌 `200` một mình **không** chứng minh gì: phải khẳng định **nút có trên HTML**, **`OrdReturns.Status`**
    # và **`OrdOrderLines.ReturnedQuantity`** — cột cuối là phép đo *"giữ chỗ đã được TRẢ LẠI"* (`GiamTra`).
    #
    # 🚨 **BỘ GUID RIÊNG (`b0…b3`)**: không đụng chuỗi 14 ca `S14-E*` ở trên — phiếu `fd` **phải** giữ
    # `Approved|PartiallyReceived` cho `S14-E12`; huỷ nó sẽ làm ca đó ĐỎ vì lý do vô hình.
    # 🔒 `ReturnNumber` bắt đầu `K97E2E-RT-HUY-` ⇒ tiền đề đầu phiên (`OrdOrders.Number like 'K97E2E-%'`) bắt
    # được rác của lượt chạy trước; GUID nằm trong khối `e0000000-…` ⇒ `kiem-db.ps1` nhóm ⑥ cũng quét.
    $idDonHuy = 'e0000000-0000-0000-0000-0000000000b0'
    $idDongDonHuy = 'e0000000-0000-0000-0000-0000000000b1'
    $idPhieuHuy = 'e0000000-0000-0000-0000-0000000000b2'
    $idDongTraHuy = 'e0000000-0000-0000-0000-0000000000b3'

    # ⚠️ Dọn TRƯỚC (phòng lượt chạy trước bị kill giữa đường) — 🔒 đúng thứ tự FK:
    # `OrdReturnHistory`/`OrdReturnLines` → `OrdReturns` → `OrdOrderLines` → `OrdOrders`.
    Invoke-Psql -Sql @'
delete from "OrdReturnHistory" where "ReturnId" = 'e0000000-0000-0000-0000-0000000000b2';
'@ | Out-Null

    Invoke-Psql -Sql @'
delete from "OrdReturnLines" where "ReturnId" = 'e0000000-0000-0000-0000-0000000000b2';
'@ | Out-Null

    Invoke-Psql -Sql @'
delete from "OrdReturns" where "Id" = 'e0000000-0000-0000-0000-0000000000b2';
'@ | Out-Null

    Invoke-Psql -Sql @'
delete from "OrdOrderLines" where "OrderId" = 'e0000000-0000-0000-0000-0000000000b0';
'@ | Out-Null

    Invoke-Psql -Sql @'
delete from "OrdOrders" where "Id" = 'e0000000-0000-0000-0000-0000000000b0';
'@ | Out-Null

    # ── TIỀN ĐỀ: đơn `Delivered` + dòng đơn **ĐÃ GIỮ CHỖ** `ReturnedQuantity = 2` + phiếu `Requested` ─────
    # 🔑 `ReturnedQuantity = 2` là **đúng trạng thái sau khi tạo phiếu**: `TaoPhieuAsync` gọi `OrderLine.TangTra`
    # (giữ chỗ) ⇒ nếu gieo `0` thì ca huỷ **không** đo được `GiamTra` (phép đo sẽ xanh một cách vô nghĩa).
    TiemVaoDb -Sql @'
insert into "OrdOrders" ("Id","TenantId","Number","ChannelCode","CustomerId","Status","PaymentStatus","Currency","Subtotal","DiscountTotal","TaxTotal","ShippingTotal","GrandTotal","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted","FulfillmentStatus","FulfillmentVersion","PaymentVersion","ReconciliationStatus","ReconciliationVersion","ReturnStatus","ClosureVersion","IsCancelled","RowVersion")
values ('e0000000-0000-0000-0000-0000000000b0',null,'K97E2E-RT-HUY-DON','web',null,4,2,'VND',250000,0,0,0,250000,'{}','k97e2erthuydon',now(),false,5,1,0,0,0,1,1,false,0);
'@ -KiemSql @'
select count(*)::text from "OrdOrders" where "Id" = 'e0000000-0000-0000-0000-0000000000b0' and "ReturnStatus" = 1;
'@ -SoDongMongDoi 1 | Out-Null

    TiemVaoDb -Sql @'
insert into "OrdOrderLines" ("Id","TenantId","OrderId","Sku","Quantity","UnitPrice","DiscountAmount","TaxAmount","CreationTime","IsDeleted","ReturnedQuantity")
values ('e0000000-0000-0000-0000-0000000000b1',null,'e0000000-0000-0000-0000-0000000000b0','K97E2E-SKU-RT-HUY',2,125000,0,0,now(),false,2);
'@ -KiemSql @'
select count(*)::text from "OrdOrderLines" where "Id" = 'e0000000-0000-0000-0000-0000000000b1' and "ReturnedQuantity" = 2;
'@ -SoDongMongDoi 1 | Out-Null

    TiemVaoDb -Sql @'
insert into "OrdReturns" ("Id","TenantId","OrderId","ReturnNumber","ChannelCode","Status","GoodsStatus","ReasonCode","ReasonText","WarehouseId","RefundMethod","RefundedAmount","RefundCurrency","RequestedByActorType","RequestedByActorId","IdempotencyKey","PayloadHash","Version","CorrelationId","ReceivedAtUtc","ClosedAtUtc","ExtraProperties","ConcurrencyStamp","CreationTime","IsDeleted","RefundStatus")
values ('e0000000-0000-0000-0000-0000000000b2',null,'e0000000-0000-0000-0000-0000000000b0','K97E2E-RT-HUY-001','web',0,0,'KHONG_HOP','K97E2E probe HUY phieu','e0000000-0000-0000-0000-0000000000e6',2,0,'VND','Staff',null,'K97E2E-RT-HUY-1','bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb',0,'',null,null,'{}','k97e2erthuy',now(),false,1);
'@ -KiemSql @'
select count(*)::text from "OrdReturns" where "Id" = 'e0000000-0000-0000-0000-0000000000b2' and "Status" = 0;
'@ -SoDongMongDoi 1 | Out-Null

    TiemVaoDb -Sql @'
insert into "OrdReturnLines" ("Id","TenantId","ReturnId","OrderLineId","Sku","Quantity","ReceivedQuantity","Disposition","UnitPriceSnapshot","DiscountAmountSnapshot","TaxAmountSnapshot","RefundAmount","LedgerEntryId","CreationTime","IsDeleted","OrderLineQuantitySnapshot","ReturnedBeforeQuantity","OrderDiscountAllocatedSnapshot","OrderTaxAllocatedSnapshot")
values ('e0000000-0000-0000-0000-0000000000b3',null,'e0000000-0000-0000-0000-0000000000b2','e0000000-0000-0000-0000-0000000000b1','K97E2E-SKU-RT-HUY',2,0,0,125000,0,0,250000,null,now(),false,2,0,0,0);
'@ -KiemSql @'
select count(*)::text from "OrdReturnLines" where "Id" = 'e0000000-0000-0000-0000-0000000000b3';
'@ -SoDongMongDoi 1 | Out-Null

    if (-not $tokenTra) {
        Kq 'S14-E15 phiếu Requested có NÚT "Huỷ phiếu" + ô lý do bắt buộc' $false 'bo qua vi thieu token'
        Kq 'S14-E16 🚨 chiều ngược: phiếu ĐÃ NHẬN HÀNG không có nút Huỷ' $false 'bo qua vi thieu token'
        Kq 'S14-E17 POST huỷ qua HTML => DB OrdReturns.Status = 3 (Cancelled)' $false 'bo qua vi thieu token'
        Kq 'S14-E18 🚨 huỷ => dòng đơn ReturnedQuantity = 0 (TRẢ LẠI chỗ đã giữ, đối xứng GiamTra)' $false 'bo qua vi thieu token'
        Kq 'S14-E18b huỷ phiếu => đơn về Open: ReturnStatus = 0 · ClosureVersion = 2 (CR-3)' $false 'bo qua vi thieu token'
        Kq 'S14-E19 huỷ LẦN HAI => hiện mã eCommerce:Sales:0010 (không 500)' $false 'bo qua vi thieu token'
        Kq 'S14-E20 🚨 guard KHÔNG nuốt: DB vẫn 3|0 sau lần huỷ thứ hai' $false 'bo qua vi thieu token'
    }
    else {
        $trangHuy = TaiTrang -DuongDan ("/TraHang?donId=" + $idDonHuy) -TepLuu (Join-Path $thuMucTam 'trahang-huy.html')
        $htmlHuy = GiaiMaHtml $trangHuy.Html

        $giuChoTruoc = (@(Invoke-Psql -Sql @'
select "ReturnedQuantity"::text from "OrdOrderLines" where "Id" = 'e0000000-0000-0000-0000-0000000000b1';
'@) -join '').Trim()

        Kq 'S14-E15 phiếu Requested có NÚT "Huỷ phiếu" + ô lý do bắt buộc (và dòng đơn đang GIỮ CHỖ = 2)' `
            (($trangHuy.Ma -eq '200') -and ($htmlHuy -match ('nut-huy-' + $idPhieuHuy)) -and ($htmlHuy -match 'Lý do huỷ \(bắt buộc\)') -and ($giuChoTruoc -eq '2')) `
            ("HTTP " + $trangHuy.Ma + " · ReturnedQuantity truoc khi huy = " + $giuChoTruoc + " (mong doi 2)")

        # 🚨 **CHIỀU NGƯỢC — nút phải BIẾN MẤT khi đã nhận hàng** (guard của `OrderReturn.Huy`). 📌 Dùng trang
        # **sau khi nhận 1/2** của phiếu `fd` (`Approved|PartiallyReceived`): nếu nút vẫn hiện thì người dùng bấm
        # và nhận `Sales:0010` — đúng loại "mời bấm sai" mà ẩn nút tồn tại để tránh.
        Kq 'S14-E16 🚨 chiều ngược: phiếu ĐÃ NHẬN HÀNG (Approved|PartiallyReceived) KHÔNG có nút Huỷ' `
            (-not ($htmlNhan -match ('nut-huy-' + $idPhieuTra))) 'an nut theo dung guard cua entity'

        # ── POST HUỶ QUA FORM THẬT (token thật + lý do) ────────────────────────────────────────────────
        $tepHuy = Join-Path $thuMucTam 'trahang-huy-ket-qua.html'
        $maHuy = ([string](& $curl -s -b $jar -c $jar -L -o $tepHuy -w '%{http_code}' `
            --data-urlencode ("__RequestVerificationToken=" + $tokenTra) `
            --data-urlencode ("id=" + $idPhieuHuy) `
            --data-urlencode ("donId=" + $idDonHuy) `
            --data-urlencode 'lyDo=Khach doi y, huy phieu tra (K97E2E)' `
            ($web + '/TraHang/Huy'))).Trim()

        $htmlHuyKq = if (Test-Path $tepHuy) {
            GiaiMaHtml ([System.IO.File]::ReadAllText($tepHuy, [Text.Encoding]::UTF8))
        } else { '' }

        # 🔒 ĐO BẰNG DB: `200` chỉ chứng minh **trang chạy**; cột `Status` mới trả lời *"lệnh bấm có tác dụng"*.
        $statusSauHuy = (@(Invoke-Psql -Sql @'
select "Status"::text || '|' || "Version"::text from "OrdReturns" where "Id" = 'e0000000-0000-0000-0000-0000000000b2';
'@) -join '').Trim()

        Kq 'S14-E17 POST huỷ qua HTML => DB OrdReturns.Status = 3 (Cancelled)' `
            (($maHuy -eq '200') -and ($htmlHuyKq -match 'Đã HUỶ phiếu K97E2E-RT-HUY-001') -and ($statusSauHuy -eq '3|1')) `
            ("HTTP " + $maHuy + " · Status|Version = " + $statusSauHuy + " (mong doi 3|1)")

        # 🔑 **PHÉP ĐO ĐỐI XỨNG `GiamTra`** — `OrderReturnService.HuyAsync` gọi `TraLaiDaGiuAsync` ⇒ `GiamTra`.
        # 📌 Nếu controller chỉ đổi `Status` (không đi qua service) thì `ReturnedQuantity` **vẫn 2** ⇒ hàng bị
        # **khoá vĩnh viễn** và ca này ĐỎ. Đây là lý do phải đo **cột dòng đơn**, không chỉ cột phiếu.
        $giuChoSauHuy = (@(Invoke-Psql -Sql @'
select "ReturnedQuantity"::text from "OrdOrderLines" where "Id" = 'e0000000-0000-0000-0000-0000000000b1';
'@) -join '').Trim()

        Kq 'S14-E18 🚨 huỷ => dòng đơn ReturnedQuantity = 0 (TRẢ LẠI chỗ đã giữ, đối xứng GiamTra)' `
            ($giuChoSauHuy -eq '0') ("ReturnedQuantity sau huy = " + $giuChoSauHuy + " (mong doi 0)")

        # 🔑 CR-3 (`SAL-006`): huỷ phiếu còn mở duy nhất của đơn ⇒ trục kết thúc của đơn về `Open (0)` và
        # `ClosureVersion` tăng từ 1 (tiền đề) lên 2 — đo trên cột đơn, không suy từ cột phiếu.
        $donSauHuy = (@(Invoke-Psql -Sql @'
select "ReturnStatus"::text || '|' || "ClosureVersion"::text from "OrdOrders" where "Id" = 'e0000000-0000-0000-0000-0000000000b0';
'@) -join '').Trim()

        Kq 'S14-E18b huỷ phiếu => đơn về Open: ReturnStatus = 0 · ClosureVersion = 2 (CR-3)' `
            ($donSauHuy -eq '0|2') ("ReturnStatus|ClosureVersion = " + $donSauHuy + " (mong doi 0|2)")

        # ── CHIỀU NGƯỢC: HUỶ LẦN HAI ⇒ ĐÚNG MÃ, KHÔNG 500, KHÔNG GHI THÊM ────────────────────────────
        # 🚨 Cùng một POST lần hai ⇒ `OrderReturn.Huy` ném `Sales:0010` ("Phiếu đã kết thúc"). 🔒 Ta khẳng định
        # **cả hai**: HTML có mã (controller bắt `BusinessException`) **và** DB không đổi (guard không bị nuốt).
        # 📌 Nếu `GiamTra` chạy lần hai thì `ReturnedQuantity` âm — đây cũng là hàng rào chống trừ hai lần.
        $tepHuy2 = Join-Path $thuMucTam 'trahang-huy-2.html'
        $maHuy2 = ([string](& $curl -s -b $jar -c $jar -L -o $tepHuy2 -w '%{http_code}' `
            --data-urlencode ("__RequestVerificationToken=" + $tokenTra) `
            --data-urlencode ("id=" + $idPhieuHuy) `
            --data-urlencode ("donId=" + $idDonHuy) `
            --data-urlencode 'lyDo=Huy lan hai (K97E2E)' `
            ($web + '/TraHang/Huy'))).Trim()

        $htmlHuy2 = if (Test-Path $tepHuy2) {
            GiaiMaHtml ([System.IO.File]::ReadAllText($tepHuy2, [Text.Encoding]::UTF8))
        } else { '' }

        Kq 'S14-E19 huỷ LẦN HAI => hiện mã eCommerce:Sales:0010 (không 500)' `
            (($maHuy2 -eq '200') -and ($htmlHuy2 -match 'eCommerce:Sales:0010')) ("HTTP " + $maHuy2)

        $statusHuy2 = (@(Invoke-Psql -Sql @'
select "Status"::text from "OrdReturns" where "Id" = 'e0000000-0000-0000-0000-0000000000b2';
'@) -join '').Trim()

        $giuChoHuy2 = (@(Invoke-Psql -Sql @'
select "ReturnedQuantity"::text from "OrdOrderLines" where "Id" = 'e0000000-0000-0000-0000-0000000000b1';
'@) -join '').Trim()

        Kq 'S14-E20 🚨 guard KHÔNG nuốt: DB vẫn 3|0 sau lần huỷ thứ hai' `
            (($statusHuy2 -eq '3') -and ($giuChoHuy2 -eq '0')) `
            ("Status = " + $statusHuy2 + " (3) · ReturnedQuantity = " + $giuChoHuy2 + " (0)")
    }

    # ══════════════════════════════════════════════════════════════════════════════════════════
    # ⑨ 🆕 `S8` — THANH TOAN **END-TO-END** TOI TRANG KET QUA (don -> giao dich -> cong -> IPN -> ket qua)
    # ══════════════════════════════════════════════════════════════════════════════════════════
    # 🔒 Chuoi duoc do **dung nhu nguoi dung di**: POST form co token that → `302` sang **cong** →
    # bam nut o cong → cong **ky HMAC that** roi goi **endpoint IPN that** (Host :5000) → chuyen ve
    # **trang ket qua**. 📌 Khong buoc nao duoc bo qua: do la dieu kien de goi la *"end-to-end"*.
    $dathangSp = TaiTrang -DuongDan '/DatHang' -TepLuu (Join-Path $thuMucTam 'dathang-thanhtoan.html')
    $htmlDathangSp = GiaiMaHtml $dathangSp.Html

    # 🔑 Tien de: o "Thanh toan ngay" chi render khi nguoi dung co `eCommerce.Payments.Default`.
    # Neu khong co o nay thi moi ca sau **vo nghia** (`ThanhToanNgay` khong bao gio duoc gui).
    Kq 'S8-P1 /DatHang có ô "Thanh toán ngay" (quyền Payments.Default)' `
        ($htmlDathangSp -match 'id="ThanhToanNgay"') 'o chon chi hien khi co quyen'

    $mTokenTt = [regex]::Match($dathangSp.Html, 'name="__RequestVerificationToken"[^>]*value="(?<t>[^"]+)"')

    if (-not $mTokenTt.Success) {
        Kq 'S8-P2 có token chống giả mạo trên /DatHang' $false 'KHONG co token ⇒ khong POST duoc'
    }
    else {
        Kq 'S8-P2 có token chống giả mạo trên /DatHang' $true 'token that tu trang'
        $tokenTt = $mTokenTt.Groups['t'].Value

        # ── ① DAT HANG + THANH TOAN NGAY ⇒ phai `302` sang CONG (khong render lai trang dat hang) ──
        $khoaP1 = 'K97E2E-P1'
        $kqPostP1 = ([string](& $curl -s -b $jar -c $jar -o (Join-Path $thuMucTam 'dathang-p1.html') -w '%{http_code}|%{redirect_url}' `
            --data-urlencode ("__RequestVerificationToken=" + $tokenTt) `
            --data-urlencode 'KhoId=e0000000-0000-0000-0000-0000000000e6' `
            --data-urlencode 'Kenh=web' `
            --data-urlencode 'Sku=K97E2E-SKU-P1' `
            --data-urlencode 'SoLuong=1' `
            --data-urlencode 'Thue=0.1' `
            --data-urlencode ("KhoaCheckout=" + $khoaP1) `
            --data-urlencode 'KhachId=' `
            --data-urlencode 'ThanhToanNgay=true' `
            ($web + '/DatHang'))).Trim()

        $phanP1 = $kqPostP1.Split('|')
        $maPostP1 = $phanP1[0]
        $urlCongP1 = if ($phanP1.Count -gt 1) { $phanP1[1] } else { '' }

        Kq 'S8-P3 🚨 POST /DatHang (Thanh toán ngay) => 302 sang TRANG CỔNG' `
            (($maPostP1 -eq '302') -and ($urlCongP1 -match '/pay-gia-lap/')) `
            ("HTTP " + $maPostP1 + " · Location = " + $urlCongP1)

        # ── ② TRANG CONG GIA LAP: phai render 3 nut + so tien DUNG (110.000 = 100.000 + thue 10%) ──
        # 📌 `GrandTotal` chu khong phai gia niem yet: do la con so **that** cua don va cung la so gui len cong.
        # 🔑 Dinh dang `N0` theo culture may chu (en-US) ⇒ `110,000`; viet `110.000` se la **phep do sai**
        # (bai hoc `S7` §: cot `numeric` in `7.0000` khien 3 ca DO GIA).
        $tepCong = Join-Path $thuMucTam 'pay-gia-lap.html'
        $maCong = ([string](& $curl -s -b $jar -c $jar -o $tepCong -w '%{http_code}' $urlCongP1)).Trim()
        $htmlCongTho = if (Test-Path $tepCong) { [System.IO.File]::ReadAllText($tepCong, [Text.Encoding]::UTF8) } else { '' }
        $htmlCong = GiaiMaHtml $htmlCongTho

        Kq 'S8-P4 trang CỔNG GIẢ LẬP: 200 + 3 nút + số tiền 110.000 (100.000 + thuế 10%)' `
            (($maCong -eq '200') -and ($htmlCong -match '\[PAY-GIA-LAP\]') -and ($htmlCong -match 'nut-thanh-cong') -and ($htmlCong -match 'nut-that-bai') -and ($htmlCong -match '110[,.]000')) `
            ("HTTP " + $maCong)

        $maThamChieuP1 = [regex]::Match($htmlCongTho, 'id="ma-tham-chieu">(?<m>[^<]+)<').Groups['m'].Value.Trim()

        # 🔑 Lay **dung** `returnUrl` ma trang cong phat ra (trong `<input name="returnUrl">`) — 📌 gui RONG thi
        # simulator chuyen ve `/DatHang` (mac dinh an toan) va ca `P7` se do vi **phep do sai**, khong phai san pham sai.
        $returnUrlP1 = [System.Net.WebUtility]::UrlDecode(
            [regex]::Match($htmlCongTho, 'name="returnUrl" value="(?<u>[^"]*)"').Groups['u'].Value)

        $sqlTrangThaiGd = @'
select "Status"::text from "PayTransactions" where "MerchantReference" = '{0}';
'@

        # 🔑 TIEN DE (quy tac ③): giao dich phai **co that** trong DB va o `Initiated` TRUOC khi bam nut.
        # 📌 Thieu buoc nay thi mot ca "da thanh toan" co the xanh vi ly do hoan toan khac.
        $trangThaiGdTruoc = (@(Invoke-Psql -Sql ($sqlTrangThaiGd -f $maThamChieuP1)) -join '').Trim()

        Kq 'S8-P5 tiền đề: giao dịch ở `Initiated` (0) trước khi bấm nút ở cổng' `
            ($trangThaiGdTruoc -eq '0') ("Status = " + $trangThaiGdTruoc + " · ma = " + $maThamChieuP1)

        $mTokenCong = [regex]::Match($htmlCongTho, 'name="__RequestVerificationToken"[^>]*value="(?<t>[^"]+)"')

        if (-not $mTokenCong.Success) {
            Kq 'S8-P6 có token chống giả mạo trên trang cổng' $false 'KHONG co token ⇒ khong POST duoc'
        }
        else {
            Kq 'S8-P6 có token chống giả mạo trên trang cổng' $true 'token that tu trang'
            $tokenCong = $mTokenCong.Groups['t'].Value

            $tepKetQuaP1 = Join-Path $thuMucTam 'ketqua-p1.html'
            $maKetQuaP1 = ([string](& $curl -s -L -b $jar -c $jar -o $tepKetQuaP1 -w '%{http_code}' `
                --data-urlencode ("__RequestVerificationToken=" + $tokenCong) `
                --data-urlencode ("returnUrl=" + $returnUrlP1) `
                --data-urlencode 'ketQua=thanh-cong' `
                ('http://localhost:5100/pay-gia-lap/' + [uri]::EscapeDataString($maThamChieuP1)))).Trim()

            $htmlKetQuaP1 = GiaiMaHtml ([System.IO.File]::ReadAllText($tepKetQuaP1, [Text.Encoding]::UTF8))

            Kq 'S8-P7 🚨 bấm "Thành công" ở cổng => TRANG KẾT QUẢ (200)' `
                (($maKetQuaP1 -eq '200') -and ($htmlKetQuaP1 -match '\[DATHANG-KET-QUA\]')) `
                ("HTTP " + $maKetQuaP1)

            Kq 'S8-P8 🚨 trang kết quả nói "ĐÃ THANH TOÁN"' `
                ($htmlKetQuaP1 -match 'ĐÃ THANH TOÁN') 'trang thai DOC TU DB, khong tu query string'

            $sauIpn = (@(Invoke-Psql -Sql ($sqlTrangThaiGd -f $maThamChieuP1)) -join '').Trim()

            Kq 'S8-P9 🚨 DB: giao dịch => Succeeded (2) — không tin HTTP 200 của trang' `
                ($sauIpn -eq '2') ("Status = " + $sauIpn)

            # 🚨 CAU NOI `Order.PaymentStatus` la **su kien**, khong phai cung transaction ⇒ 🔑 cho CO HAN
            # (khong ngu mu): hoi DB moi 200 ms, han tinh theo DONG HO. 📌 Neu ket luan ngay thi ca nay DO **ngau nhien**
            # va do se la mot ca "flaky" — thu te hon mot ca do that.
            $sqlThanhToanDon = @'
select "PaymentStatus"::text from "OrdOrders" where "Number" = '{0}';
'@

            # HAN CHO (D-448), DUNG CHUNG cho S8-P10 va S8-P14. Duong cau noi: `PaymentSucceededEto`/`PaymentFailedEto`
            # -> outbox (`OutboxSender`) -> inbox -> `OrderPaymentStatusHandler`.
            # Nguon: hop dong XC-002 = NFR-XC-002-001 (relay p95 <= 2 s) + NFR-XC-002-013 (inbox: enqueue -> handler
            # xong p95 < 5 s) = 7 s. KHONG sua so nay khi hop dong khong doi.
            $hanCauNoiThanhToanGiay = 7

            $thanhToanDon = ''
            $datP10 = $false
            $dongHoP10 = [System.Diagnostics.Stopwatch]::StartNew()

            do {
                $thanhToanDon = (@(Invoke-Psql -Sql ($sqlThanhToanDon -f 'WEB-K97E2E-P1')) -join '').Trim()
                $datP10 = ($thanhToanDon -eq '2')

                if ($datP10) { break }

                Start-Sleep -Milliseconds 200
            } while ($dongHoP10.Elapsed.TotalSeconds -lt $hanCauNoiThanhToanGiay)

            $giayP10 = ('{0:0.0}' -f $dongHoP10.Elapsed.TotalSeconds).Replace('.', ',')

            Kq 'S8-P10 🚨 cầu nối: đơn => PaymentStatus = Paid (2) qua ETO' `
                $datP10 ("PaymentStatus = {0} sau {1} s (han {2} s)" -f $thanhToanDon, $giayP10, $hanCauNoiThanhToanGiay)

            # ── ③ CHIEU NGUOC QUAN TRONG NHAT: `vnp_ResponseCode=00` tren URL **KHONG** lam don thanh da tra ──
            # 🔑 Day la bat bien `PAY-001` D2. 📌 Neu trang tin query string thi bat ky ai go mot URL cung
            # "thanh toan xong" trong mat nguoi van hanh ⇒ **giao hang mien phi**.
            $khoaP2 = 'K97E2E-P2'
            $kqPostP2 = ([string](& $curl -s -b $jar -c $jar -o (Join-Path $thuMucTam 'dathang-p2.html') -w '%{http_code}|%{redirect_url}' `
                --data-urlencode ("__RequestVerificationToken=" + $tokenTt) `
                --data-urlencode 'KhoId=e0000000-0000-0000-0000-0000000000e6' `
                --data-urlencode 'Kenh=web' `
                --data-urlencode 'Sku=K97E2E-SKU-P1' `
                --data-urlencode 'SoLuong=1' `
                --data-urlencode 'Thue=0.1' `
                --data-urlencode ("KhoaCheckout=" + $khoaP2) `
                --data-urlencode 'KhachId=' `
                --data-urlencode 'ThanhToanNgay=true' `
                ($web + '/DatHang'))).Trim()

            $urlCongP2 = $kqPostP2.Split('|')[1]

            $tepCongP2 = Join-Path $thuMucTam 'pay-gia-lap-2.html'
            & $curl -s -b $jar -c $jar -o $tepCongP2 -w '%{http_code}' $urlCongP2 | Out-Null
            $htmlCongP2Tho = [System.IO.File]::ReadAllText($tepCongP2, [Text.Encoding]::UTF8)
            $maThamChieuP2 = [regex]::Match($htmlCongP2Tho, 'id="ma-tham-chieu">(?<m>[^<]+)<').Groups['m'].Value.Trim()

            # 🚨 Go thang URL kem `vnp_ResponseCode=00` — **nhu ke tan cong** (chua co IPN nao duoc gui).
            $tepGiaP2 = Join-Path $thuMucTam 'ketqua-p2-gia.html'
            & $curl -s -b $jar -c $jar -o $tepGiaP2 -w '%{http_code}' `
                ($web + '/DatHang/KetQua?ma=' + [uri]::EscapeDataString($maThamChieuP2) + '&vnp_ResponseCode=00&vnp_TransactionStatus=00') | Out-Null
            $htmlGiaP2 = GiaiMaHtml ([System.IO.File]::ReadAllText($tepGiaP2, [Text.Encoding]::UTF8))

            Kq 'S8-P11 🚨 `?vnp_ResponseCode=00` trên URL KHÔNG làm đơn thành đã thanh toán (D2)' `
                (($htmlGiaP2 -notmatch 'ĐÃ THANH TOÁN') -and ($htmlGiaP2 -match 'CHƯA thanh toán')) `
                'trang thai doc tu DB, KHONG tu query string'

            $trangThaiP2 = (@(Invoke-Psql -Sql ($sqlTrangThaiGd -f $maThamChieuP2)) -join '').Trim()

            Kq 'S8-P12 và DB vẫn `Initiated` (không có đường nào khác ghi "đã trả")' `
                ($trangThaiP2 -eq '0') ("Status = " + $trangThaiP2)

            # ── ④ NHANH THAT BAI (do ca hai chieu: thanh cong o tren, that bai o day) ──────────────
            $mTokenCong2 = [regex]::Match($htmlCongP2Tho, 'name="__RequestVerificationToken"[^>]*value="(?<t>[^"]+)"')

            $tepKetQuaP2 = Join-Path $thuMucTam 'ketqua-p2.html'
            & $curl -s -L -b $jar -c $jar -o $tepKetQuaP2 -w '%{http_code}' `
                --data-urlencode ("__RequestVerificationToken=" + $mTokenCong2.Groups['t'].Value) `
                --data-urlencode 'returnUrl=' `
                --data-urlencode 'ketQua=that-bai' `
                ('http://localhost:5100/pay-gia-lap/' + [uri]::EscapeDataString($maThamChieuP2)) | Out-Null

            $trangThaiP2Sau = (@(Invoke-Psql -Sql ($sqlTrangThaiGd -f $maThamChieuP2)) -join '').Trim()

            Kq 'S8-P13 🚨 cổng báo THẤT BẠI => DB Failed (3)' `
                ($trangThaiP2Sau -eq '3') ("Status = " + $trangThaiP2Sau)

            # 🔑 `PaymentStatus = 5` (Failed) la **thiet ke dung** cua cau noi: cong bao that bai ⇒ don sang
            # `Failed`, **khong** phai `Paid`. 📌 `Unpaid (0)` moi la con so SAI o day — va do chinh la dieu
            # ban dau toi ky vong (doan, khong doc `LuatCauNoiThanhToan`) ⇒ ca kiem do **vi phep do sai**.
            #
            # ⏱️ **24/10/2026 — OUTBOX (P0 #3):** cau noi nay di qua `IDistributedEventBus` **có outbox**
            # (`XC-002` D1) ⇒ handler chạy **SAU commit**, do `OutboxSender` relay (nhịp 2 s). 📌 Đọc DB ngay
            # sau HTTP là **đọc trước khi event được phát** ⇒ `0 (Unpaid)` — đúng lỗi `S8-P14` gặp đầu tiên.
            # ✅ Cách đúng: **hỏi DB có hạn** như `S8-P10` (đã làm từ trước) — không ngủ mù, không nới điều kiện.
            $thanhToanDon2 = ''
            $datP14 = $false
            $dongHoP14 = [System.Diagnostics.Stopwatch]::StartNew()

            do {
                $thanhToanDon2 = (@(Invoke-Psql -Sql ($sqlThanhToanDon -f 'WEB-K97E2E-P2')) -join '').Trim()
                $datP14 = ($thanhToanDon2 -eq '5')

                if ($datP14) { break }

                Start-Sleep -Milliseconds 200
            } while ($dongHoP14.Elapsed.TotalSeconds -lt $hanCauNoiThanhToanGiay)

            $giayP14 = ('{0:0.0}' -f $dongHoP14.Elapsed.TotalSeconds).Replace('.', ',')

            Kq 'S8-P14 cổng báo THẤT BẠI => đơn sang Failed (5), KHÔNG phải Paid (2)' `
                $datP14 ("PaymentStatus = {0} sau {1} s (han {2} s, mong doi 5 = Failed)" -f $thanhToanDon2, $giayP14, $hanCauNoiThanhToanGiay)

            # CHAN DOAN CHI THONG TIN (D-448): P10 khong dat => "den muon" hay "khong bao gio"? Khong goi `Kq`,
            # khong doi mau ca nao; psql loi o day cung khong duoc lam dung cac ca phia sau.
            if (-not $datP10) {
                try {
                    $docLaiP1 = (@(Invoke-Psql -Sql ($sqlThanhToanDon -f 'WEB-K97E2E-P1')) -join '').Trim()
                    $giayDocLai = ('{0:0.0}' -f $dongHoP10.Elapsed.TotalSeconds).Replace('.', ',')

                    # Outbox: ABP xoa dong sau khi phat ⇒ con dong nao la chua phat. Inbox: `Status` 0 = cho,
                    # 1 = bo (Discarded), 2 = da xu ly.
                    $outboxCon = (@(Invoke-Psql -Sql @'
select count(*)::text from "AbpEventOutbox";
'@) -join '').Trim()
                    $inboxCon = (@(Invoke-Psql -Sql @'
select count(*) filter (where "Status" = 0)::text || ' cho, ' || count(*) filter (where "Status" = 1)::text || ' bo' from "AbpEventInbox";
'@) -join '').Trim()

                    Write-Output ("   [S8-P10-CHAN-DOAN] don P1 doc lai sau {0} s: PaymentStatus = {1} ; AbpEventOutbox chua phat = {2} ; AbpEventInbox chua xu ly = {3}" -f $giayDocLai, $docLaiP1, $outboxCon, $inboxCon)
                }
                catch {
                    Write-Output ("   [S8-P10-CHAN-DOAN] khong doc duoc: {0}" -f $_.Exception.Message)
                }
            }
        }
    }

    # ── ⑥b `SAL-003` #7 — UI 4 TRỤC + LỊCH SỬ (`/DonHang/ChiTiet`) ─────────────────────────────
    # 🔑 VÌ SAO PHẢI ĐO HTML: `OrderStatusAppService` có unit test, nhưng *"trang có hiện 4 trục"* là
    # chuyện khác — Razor sai tên property / thiếu `using` thì **unit test không thấy** (bài học `web-001` #1).
    $idDonUi = 'e0000000-0000-0000-0000-0000000000e2'
    $htmlDonUi = GiaiMaHtml (TaiTrang -DuongDan ('/DonHang/ChiTiet/' + $idDonUi) -TepLuu (Join-Path $thuMucTam 'donhang-chitiet.html')).Html

    Kq 'SAL-U1 🚨 trang chi tiết đơn có BẢNG 4 TRỤC (trạng thái suy ra, không sửa tay)' `
        (($htmlDonUi -match 'id="bang-truc"') -and ($htmlDonUi -match 'id="truc-thuc-hien"') -and ($htmlDonUi -match 'id="trang-thai-suy-ra"')) `
        'co bang-truc + truc-thuc-hien + trang-thai-suy-ra'

    Kq 'SAL-U2 🚨 lịch sử trạng thái render (bảng hoặc thông báo rỗng)' `
        (($htmlDonUi -match 'id="bang-lich-su"') -or ($htmlDonUi -match 'id="lich-su-rong"') -or ($htmlDonUi -match 'id="lich-su-khong-quyen"')) `
        'co khoi lich su'

    # ── ⑦ TONG KET ──────────────────────────────────────────────────────────────────────────
    $soDat = @($ketQua | Where-Object { $_.Dat }).Count

    Write-Output ''
    Write-Output ("E2E: {0}/{1} ca DAT" -f $soDat, $ketQua.Count)

    if ($soDat -ne $ketQua.Count) {
        Write-Output 'CAC CA KHONG DAT:'
        foreach ($k in ($ketQua | Where-Object { -not $_.Dat })) {
            Write-Output ("   🚨 {0} :: {1}" -f $k.Ten, $k.ChiTiet)
        }
    }
}
finally {
    # 🔒 **DON DEP — KE CA KHI DO.** 📌 Mot ca E2E nem giua duong ma khong don se de lai **du lieu probe**
    # ⇒ va lan sau `kiem-db.ps1` se **DO** vi **ly do vo hinh**.

    # ① Don du lieu probe.
    try {
        # 🔑 **THU TU QUAN TRONG: DONG HANG TRUOC, KHACH SAU.**
        # 📌 `OrdOrders.CustomerId` tro toi `CusCustomers` ⇒ ⚠️ xoa khach truoc se **vi pham khoa ngoai**
        # (hoac de lai don **mo coi**), va 🔒 lan sau ca `D8` se do vi **ly do vo hinh**.
        Invoke-Psql -Sql @'
delete from "OrdOrderLines" where "OrderId" = 'e0000000-0000-0000-0000-0000000000e2';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "OrdOrders" where "Id" = 'e0000000-0000-0000-0000-0000000000e2';
'@ | Out-Null

        # 🚨 **XOA NHAT KY KIEM TOAN CUA PROBE** (`CUS-001` §22) — 📌 `CusDataExportLogs` la bang **DU LIEU
        # THAT** (khong phai bang trong nhu `CusCustomers`), nen ⚠️ no **KHONG** nam trong danh sach
        # *"phai rong"* cua `kiem-db.ps1` ⇒ 🔑 neu khong don thi no **tich luy** qua moi lan chay
        # (📌 va do la **dung** voi bang that — nhung **sai** voi mot lan chay probe).
        # ── 🚨 `S3`: don DON probe SINH TỪ `/DatHang` — 🔒 PHAI XOÁ **TRƯỚC** khi xoá khách ──────────
        # 📌 `OrdOrders.CustomerId` trỏ tới `CusCustomers` ⇒ xoá khách trước sẽ **vi phạm khoá ngoại**
        # (hoặc để lại đơn mồ côi) ⇒ lần sau ca `S6`/`D8` đỏ vì **lý do vô hình**.
        # 🔑 Hôm nay các lần POST đó **không** tạo được đơn (SKU probe không có giá) — 📌 nhưng đơn dọn dẹp
        # phải đúng **kể cả khi hành vi đổi** (nếu sau này có bảng giá cho SKU đó, ca "khách không bị chặn"
        # sẽ **tạo đơn thật**).
        Invoke-Psql -Sql @'
delete from "OrdOrderLines" where "OrderId" in (select "Id" from "OrdOrders" where "Number" like 'WEB-K97E2E%');
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "OrdOrders" where "Number" like 'WEB-K97E2E%';
'@ | Out-Null

        # 🆕 `S14` — dọn **phiếu trả (RMA) probe**.
        # 🔒 **THỨ TỰ KHOÁ BẮT BUỘC:** `OrdRefunds`/`OrdReturnHistory` có FK `ON DELETE RESTRICT` tới
        # `OrdReturns` ⇒ xoá phiếu trước sẽ **vi phạm khoá ngoại** (và bỏ lại rác làm `kiem-db.ps1` nhóm ⑥
        # đỏ ở **lần chạy sau** vì lý do vô hình). 📌 Đơn probe xoá sau cùng (FK `CASCADE` từ đơn → dòng đơn).
        Invoke-Psql -Sql @'
delete from "OrdRefunds" where "ReturnId" = 'e0000000-0000-0000-0000-0000000000fd';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "OrdReturnHistory" where "ReturnId" = 'e0000000-0000-0000-0000-0000000000fd';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "OrdReturnLines" where "ReturnId" = 'e0000000-0000-0000-0000-0000000000fd';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "OrdReturns" where "Id" = 'e0000000-0000-0000-0000-0000000000fd';
'@ | Out-Null

        # 🚨 **SỰ KIỆN OUTBOX/INBOX DO `DuyetAsync` SINH RA** (`Order.ChuyenKetThuc` ⇒ `OrderStatusChangedEto`).
        # 🔑 `EventData` là `bytea` ⇒ phải `encode(...,'escape')` mới đọc được GUID đơn probe bên trong.
        # 📌 Không dọn thì `probe-outbox.ps1` (bước ⑭) có thể thấy `AbpEventOutbox > 0` ở **tiền đề O00**
        # và đỏ vì một lý do **không liên quan** tới outbox.
        Invoke-Psql -Sql @'
delete from "AbpEventOutbox" where encode("EventData",'escape') like '%e0000000-0000-0000-0000-0000000000f9%';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "AbpEventInbox" where encode("EventData",'escape') like '%e0000000-0000-0000-0000-0000000000f9%';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "OrdOrderLines" where "OrderId" = 'e0000000-0000-0000-0000-0000000000f9';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "OrdOrders" where "Id" = 'e0000000-0000-0000-0000-0000000000f9';
'@ | Out-Null

        # `W30-2c` — sổ kho, tồn và chứng từ do hai đợt nhận hàng sinh ra.
        DonKhoPhieuTra

        # 🆕 `S14G` — dọn **phiếu HUỶ probe** (`b0…b3`).
        # 🔒 **THỨ TỰ BẮT BUỘC:** `OrdReturnHistory` → `OrdReturnLines` → `OrdReturns` → `OrdOrderLines` →
        # `OrdOrders` (FK `RESTRICT` từ lịch sử/dòng trả tới phiếu ⇒ xoá phiếu trước là **vi phạm FK**).
        # 📌 Kèm outbox/inbox theo GUID **đơn** huỷ: từ CR-3 (`SAL-006`), huỷ phiếu đưa đơn từ `ReturnRequested`
        # về `Open` (đổi trục kết thúc) ⇒ phải dọn theo GUID đơn, nếu không rác ở lại và làm
        # `probe-outbox.ps1` đỏ vì lý do vô hình.
        Invoke-Psql -Sql @'
delete from "OrdReturnHistory" where "ReturnId" = 'e0000000-0000-0000-0000-0000000000b2';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "OrdReturnLines" where "ReturnId" = 'e0000000-0000-0000-0000-0000000000b2';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "OrdReturns" where "Id" = 'e0000000-0000-0000-0000-0000000000b2';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "AbpEventOutbox" where encode("EventData",'escape') like '%e0000000-0000-0000-0000-0000000000b0%';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "AbpEventInbox" where encode("EventData",'escape') like '%e0000000-0000-0000-0000-0000000000b0%';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "OrdOrderLines" where "OrderId" = 'e0000000-0000-0000-0000-0000000000b0';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "OrdOrders" where "Id" = 'e0000000-0000-0000-0000-0000000000b0';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "CusDataExportLogs" where "CustomerId" = 'e0000000-0000-0000-0000-0000000000e1';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "CusCustomers" where "Id" = 'e0000000-0000-0000-0000-0000000000e1';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "CusCustomers" where "Name" like 'K97E2E%';
'@ | Out-Null

        # ── 🚨 `S3`: don DON + KHO probe ─────────────────────────────────────────────────────────
        # 🔒 Luot giu cho / so giai trinh sinh ra boi cac lan POST /DatHang (neu co) — 📌 de lai thi
        # `kiem-db.ps1` se do o nhom ⑤/⑥ vi ly do VO HINH.
        Invoke-Psql -Sql @'
delete from "InvStockReservations" where "ReferenceId" like 'Checkout:K97E2E%';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "PrcPriceCalculationRecords" where "IdempotencyKey" like 'K97E2E%';
'@ | Out-Null

        # ⚠️ Kho probe: xoa SAU CUNG (khong co FK tu dong nao, nhung giu thu tu cho de doc).
        Invoke-Psql -Sql @'
delete from "InvWarehouses" where "Id" = 'e0000000-0000-0000-0000-0000000000e6';
'@ | Out-Null

        # 🆕 `S7` — don du lieu probe cua HAN MUC + DOI SOAT.
        # 🔑 **THU TU: DONG LECH TRUOC, LUOT SAU** — `ReconRunMismatches.ReconRunId` -> `ReconRuns` la FK
        # `Restrict` ⇒ xoa luot truoc se **vi pham khoa ngoai** (hoac de lai dong mo coi). 📌 Chinh quy tac
        # nay da bi ghi o `handover` §4 nhung van la cho de sai nhat khi viet cleanup.
        Invoke-Psql -Sql @'
delete from "ReconRunMismatches" where "ReconRunId" = 'e0000000-0000-0000-0000-0000000000e7';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "ReconRuns" where "Id" = 'e0000000-0000-0000-0000-0000000000e7';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "InvChannelLimits" where "Id" in ('e0000000-0000-0000-0000-0000000000ea','e0000000-0000-0000-0000-0000000000eb');
'@ | Out-Null

        # 🆕 `S8` — don du lieu **storefront + thanh toan**.
        # 🔑 THU TU: giao dich TRUOC (khong co FK, nhung de doc), roi kho/ton/gia/catalog.
        # 🚨 `PayTransactions.MerchantReference` = `PAY<ngay>-WEB-K97E2E-P1-1` ⇒ 🔑 tiền tố probe nằm **GIỮA**
        # chuỗi, nên phải `like '%K97E2E%'` (bai hoc `S5-5`: `like 'K9S5%'` **khong khop** ⇒ rac o lai va
        # lan sau ca "ma on dinh" do vi **ly do vo hinh**).
        Invoke-Psql -Sql @'
delete from "PayTransactions" where "MerchantReference" like '%K97E2E%';
'@ | Out-Null

        # 🚨 `S8` — **HẬU QUẢ CỦA VIỆC KHỞI ĐỘNG HOST TRONG E2E** (bai hoc do duoc ngay trong phien):
        # `InventoryReconciliationWorker` có `Timer.RunOnStart = true` ⇒ **chạy đối soát NGAY khi Host lên**.
        # Lúc đó dòng `InvItems` probe (`OnHand = 100`, sổ cái `0`) **đã được gieo** ⇒ job **ghi một dòng lệch
        # THẬT** vào `ReconRunMismatches` (đúng nghiệp vụ: tồn ≠ sổ cái). 📌 Dòng đó **không** thuộc lượt `e7`
        # nên phép dọn theo `e7` **không** chạm tới ⇒ `kiem-db.ps1` nhóm ① (`ReconRunMismatches` phải RỖNG)
        # ĐỎ. ✅ Dọn theo **SKU probe** (dữ liệu thật, chỉ xoá dòng *nói về* dữ liệu probe).
        Invoke-Psql -Sql @'
delete from "ReconRunMismatches" where "Sku" like 'K97E2E%';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "InvItems" where "Id" = 'e0000000-0000-0000-0000-0000000000ec';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "PrcPriceListItems" where "Id" in ('e0000000-0000-0000-0000-0000000000eb','e0000000-0000-0000-0000-0000000000ef');
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "PrcPriceLists" where "Id" = 'e0000000-0000-0000-0000-0000000000ea';
'@ | Out-Null

        # 🆕 `S12` — dọn **giá vốn probe** (📌 bảng TIỀN/BIÊN LỢI NHUẬN: rác ở đây làm báo cáo lãi gộp sai,
        # và `kiem-db.ps1` nhóm ⑥ tự quét GUID `e0000000-…` ⇒ lần sau sẽ đỏ vì **lý do vô hình**).
        Invoke-Psql -Sql @'
delete from "PrcCostPrices" where "Id" = 'e0000000-0000-0000-0000-0000000000f0';
'@ | Out-Null

        # 🆕 `S18` — dọn **ngân sách tồn** do ca `S18-N4` tạo (dòng sinh qua API có Id ngẫu nhiên ⇒ xoá theo SKU).
        Invoke-Psql -Sql @'
delete from "InvStockAllotmentLedgers" where "Sku" like 'K97E2E%';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "InvStockAllotments" where "Sku" like 'K97E2E%';
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "CatProductVariants" where "Id" in ('e0000000-0000-0000-0000-0000000000e9','e0000000-0000-0000-0000-0000000000ee');
'@ | Out-Null

        Invoke-Psql -Sql @'
delete from "CatProducts" where "Id" in ('e0000000-0000-0000-0000-0000000000e8','e0000000-0000-0000-0000-0000000000ed');
'@ | Out-Null

        # 🚨 **BAT LAI CO BAO MAT** — 🔑 quen buoc nay nghia la **commit mot admin KHONG bi buoc doi mat khau**.
        Invoke-Psql -Sql @'
update "AbpUsers" set "ShouldChangePasswordOnNextLogin" = true where "NormalizedUserName" = 'ADMIN';
'@ | Out-Null

        # 🔒 **KHANG DINH DA DON SACH** — ⚠️ neu khong thi ta **tin** rang da don trong khi du lieu **van con**
        # (📌 dung loai "tin sai" ma `ham-tiem.ps1` sinh ra de chong).
        $con = (@(Invoke-Psql -Sql @'
select count(*)::text from "CusCustomers" where "Name" like 'K97E2E%';
'@) -join '').Trim()

        $baoMat = (@(Invoke-Psql -Sql @'
select "ShouldChangePasswordOnNextLogin"::text from "AbpUsers" where "NormalizedUserName" = 'ADMIN';
'@) -join '').Trim()

        # 🔑 `S3`: don ca KHO probe — 📌 neu con lai thi `kiem-db.ps1` nhom ⑥ (tu do quet GUID `e0000000-…`)
        # se DO o lan chay sau, va ta se di tim mot loi **khong lien quan** (đúng loại "dữ liệu ma").
        $conKho = (@(Invoke-Psql -Sql @'
select count(*)::text from "InvWarehouses" where "Id" = 'e0000000-0000-0000-0000-0000000000e6';
'@) -join '').Trim()

        # 🆕 `S7` — khang dinh da don sach han muc + doi soat (📌 "tin la da don" la dung loai loi dang chong).
        $conHanMuc = (@(Invoke-Psql -Sql @'
select count(*)::text from "InvChannelLimits" where "Id" in ('e0000000-0000-0000-0000-0000000000ea','e0000000-0000-0000-0000-0000000000eb');
'@) -join '').Trim()

        $conLuot = (@(Invoke-Psql -Sql @'
select count(*)::text from "ReconRuns" where "Id" = 'e0000000-0000-0000-0000-0000000000e7';
'@) -join '').Trim()

        $conDongLech = (@(Invoke-Psql -Sql @'
select count(*)::text from "ReconRunMismatches" where "ReconRunId" = 'e0000000-0000-0000-0000-0000000000e7';
'@) -join '').Trim()

        Write-Output ''
        Write-Output ("   DON DEP: khach probe con={0} (mong doi 0) · kho probe con={1} (mong doi 0) · co bao mat={2} (mong doi True)" -f $con, $conKho, $baoMat)
        Write-Output ("   DON DEP (S7): han muc probe con={0} (0) · luot doi soat probe con={1} (0) · dong lech probe con={2} (0)" -f $conHanMuc, $conLuot, $conDongLech)

        # 🆕 `S8` — dem lai du lieu probe cua storefront + thanh toan
        # (📌 "tin la da don" la dung loai loi ma `ham-tiem.ps1` sinh ra de chong).
        $conGiaoDich = (@(Invoke-Psql -Sql @'
select count(*)::text from "PayTransactions" where "MerchantReference" like '%K97E2E%';
'@) -join '').Trim()

        $conCatalog = (@(Invoke-Psql -Sql @'
select count(*)::text from "CatProducts" where "Code" like 'K97E2E%';
'@) -join '').Trim()

        $conTon = (@(Invoke-Psql -Sql @'
select count(*)::text from "InvItems" where "Id" = 'e0000000-0000-0000-0000-0000000000ec';
'@) -join '').Trim()

        # 🚨 Dòng lệch do **job đối soát** sinh ra khi Host lên (xem chú thích ở phần dọn) — 📌 nếu còn thì
        # `kiem-db.ps1` nhóm ① sẽ ĐỎ ở **lần chạy sau** vì lý do **vô hình**.
        $conLechProbe = (@(Invoke-Psql -Sql @'
select count(*)::text from "ReconRunMismatches" where "Sku" like 'K97E2E%';
'@) -join '').Trim()

        Write-Output ("   DON DEP (S8): giao dich probe con={0} (0) · catalog probe con={1} (0) · ton probe con={2} (0) · dong lech probe con={3} (0)" -f $conGiaoDich, $conCatalog, $conTon, $conLechProbe)

        # 🆕 `S12` — giá vốn probe. 📌 "tin là đã dọn" là đúng loại lỗi mà `ham-tiem.ps1` sinh ra để chống.
        $conGiaVon = (@(Invoke-Psql -Sql @'
select count(*)::text from "PrcCostPrices" where "Id" = 'e0000000-0000-0000-0000-0000000000f0';
'@) -join '').Trim()

        Write-Output ("   DON DEP (S12): gia von probe con={0} (0)" -f $conGiaVon)

        # 🆕 `S14` — đếm lại **phiếu trả (RMA) probe** + sự kiện outbox/inbox của đơn probe.
        # 🔒 "Tin là đã dọn" là đúng loại lỗi mà `ham-tiem.ps1` sinh ra để chống ⇒ **đếm lại = 0**.
        $conPhieuTra = (@(Invoke-Psql -Sql @'
select count(*)::text from "OrdReturns" where "Id" = 'e0000000-0000-0000-0000-0000000000fd';
'@) -join '').Trim()

        $conDongTra = (@(Invoke-Psql -Sql @'
select count(*)::text from "OrdReturnLines" where "ReturnId" = 'e0000000-0000-0000-0000-0000000000fd';
'@) -join '').Trim()

        $conLichSuTra = (@(Invoke-Psql -Sql @'
select count(*)::text from "OrdReturnHistory" where "ReturnId" = 'e0000000-0000-0000-0000-0000000000fd';
'@) -join '').Trim()

        $conDonTra = (@(Invoke-Psql -Sql @'
select count(*)::text from "OrdOrders" where "Id" = 'e0000000-0000-0000-0000-0000000000f9';
'@) -join '').Trim()

        $conLanHoan = (@(Invoke-Psql -Sql @'
select count(*)::text from "OrdRefunds" where "ReturnId" = 'e0000000-0000-0000-0000-0000000000fd';
'@) -join '').Trim()

        $conOutboxTra = (@(Invoke-Psql -Sql @'
select count(*)::text from "AbpEventOutbox" where encode("EventData",'escape') like '%e0000000-0000-0000-0000-0000000000f9%';
'@) -join '').Trim()

        $conInboxTra = (@(Invoke-Psql -Sql @'
select count(*)::text from "AbpEventInbox" where encode("EventData",'escape') like '%e0000000-0000-0000-0000-0000000000f9%';
'@) -join '').Trim()

        Write-Output ("   DON DEP (S14): phieu tra probe con={0} (0) · dong tra con={1} (0) · lich su tra con={2} (0) · don tra con={3} (0) · outbox/inbox cua don tra con={4}/{5} (0/0) · lan hoan con={6} (0)" -f $conPhieuTra, $conDongTra, $conLichSuTra, $conDonTra, $conOutboxTra, $conInboxTra, $conLanHoan)

        $conKhoTra = (@(Invoke-Psql -Sql @'
select ((select count(*) from "InvStockLedger" where "Sku" = 'K97E2E-SKU-RT')
      + (select count(*) from "InvItems" where "Sku" = 'K97E2E-SKU-RT')
      + (select count(*) from "InvStockDocuments" where "Number" like 'TH-K97E2E-RT-001-%'))::text;
'@) -join '').Trim()

        Write-Output ("   DON DEP (S14 kho): so cai + ton + chung tu cua phieu tra probe con={0} (0)" -f $conKhoTra)

        # 🆕 `S14G` — đếm lại **phiếu HUỶ probe** (thứ tự đọc: phiếu → dòng trả → lịch sử → dòng đơn → đơn).
        # 🔒 "Tin là đã dọn" là đúng loại lỗi mà `ham-tiem.ps1` sinh ra để chống ⇒ **đếm lại = 0**.
        $conPhieuHuy = (@(Invoke-Psql -Sql @'
select count(*)::text from "OrdReturns" where "Id" = 'e0000000-0000-0000-0000-0000000000b2';
'@) -join '').Trim()

        $conDongTraHuy = (@(Invoke-Psql -Sql @'
select count(*)::text from "OrdReturnLines" where "ReturnId" = 'e0000000-0000-0000-0000-0000000000b2';
'@) -join '').Trim()

        $conLichSuHuy = (@(Invoke-Psql -Sql @'
select count(*)::text from "OrdReturnHistory" where "ReturnId" = 'e0000000-0000-0000-0000-0000000000b2';
'@) -join '').Trim()

        $conDongDonHuy = (@(Invoke-Psql -Sql @'
select count(*)::text from "OrdOrderLines" where "OrderId" = 'e0000000-0000-0000-0000-0000000000b0';
'@) -join '').Trim()

        $conDonHuy = (@(Invoke-Psql -Sql @'
select count(*)::text from "OrdOrders" where "Id" = 'e0000000-0000-0000-0000-0000000000b0';
'@) -join '').Trim()

        Write-Output ("   DON DEP (S14G): phieu HUY probe con={0} (0) · dong tra con={1} (0) · lich su con={2} (0) · dong don con={3} (0) · don con={4} (0)" -f $conPhieuHuy, $conDongTraHuy, $conLichSuHuy, $conDongDonHuy, $conDonHuy)

        if ($con -ne '0' -or $conKho -ne '0' -or $baoMat -ne 'True' -or $conHanMuc -ne '0' -or $conLuot -ne '0' -or $conDongLech -ne '0' -or $conGiaoDich -ne '0' -or $conCatalog -ne '0' -or $conTon -ne '0' -or $conLechProbe -ne '0' -or $conGiaVon -ne '0' -or $conPhieuTra -ne '0' -or $conDongTra -ne '0' -or $conLichSuTra -ne '0' -or $conDonTra -ne '0' -or $conOutboxTra -ne '0' -or $conInboxTra -ne '0' -or $conLanHoan -ne '0' -or $conKhoTra -ne '0' -or $conPhieuHuy -ne '0' -or $conDongTraHuy -ne '0' -or $conLichSuHuy -ne '0' -or $conDongDonHuy -ne '0' -or $conDonHuy -ne '0') {
            Write-Output '   🚨 DON DEP KHONG DAY DU ⇒ lan chay sau co the XANH VI DU LIEU CU.'
        }
    }
    catch {
        # ⚠️ Khong nem tiep: loi don dep **khong** duoc che loi cua ca kiem — nhung phai **noi len**.
        Write-Output ("   🚨 DON DEP THAT BAI: {0}" -f $_.Exception.Message)
    }

    # ② Dung Host + Web (🔑 mac dinh la dung — de cong TRONG cho lan sau).
    # 🆕 `S8`: Host (:5000) duoc khoi dong o buoc ③b ⇒ **PHAI** tat o day, neu khong lan chay sau
    # `kiem-tat-ca.ps1` buoc [1] se bao "cong 5000 dang bi giu" va **dung ca chuoi kiem**.
    if ($null -ne $tienTrinhHost) {
        Stop-Process -Id $tienTrinhHost.Id -Force -ErrorAction SilentlyContinue
        Start-Sleep -Seconds 1
        Write-Output '   Da dung HttpApi.Host (cong 5000 TRONG).'
    }

    # ② Dung Web (🔑 mac dinh la dung — de cong 5100 TRONG cho lan sau).
    if ($null -ne $tienTrinh -and -not $GiuWeb) {
        Stop-Process -Id $tienTrinh.Id -Force -ErrorAction SilentlyContinue
        Start-Sleep -Seconds 2
        Write-Output '   Da dung Web (cong 5100 TRONG).'
    }
    elseif ($GiuWeb) {
        Write-Output ("   ⚠️ -GiuWeb: Web VAN CHAY (pid {0}) — 🔒 nho dung truoc khi build." -f $tienTrinh.Id)
    }

    Remove-Item -Recurse -Force $thuMucTam -ErrorAction SilentlyContinue
}

$soDat = @($ketQua | Where-Object { $_.Dat }).Count

exit $(if ($soDat -ne $ketQua.Count) { 1 } else { 0 })
