# Handover N285 — chuỗi `gd3-3` / hàng `W28-1` — DỞ DANG: F0–F2b xong về tài liệu (DOC-OK), chờ người ký G2 `SHP-003-arch` (`D-631`)

> Phiên `N285` · chuỗi `gd3-3` · hàng `W28-1` (loại `code`, F0–F2b) · nhánh `feat/gd3-wp28-cod` (cắt từ `origin/tich-hop/gd3-3`) · ngày 22/12/2026.
> Thuần tài liệu: 0 `.cs`, 0 migration, 0 sửa `.github/**`.

## 1. Đã xong — việc + số đo

Build và test .NET **bỏ qua có lý do**: phiên không đổi `.cs`.

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-28` | 0 | XANH (đầu phiên và sau khi sửa dòng #6 `gd3-a`) |
| `pwsh -File tools/agents/check-feature-doc.ps1 -Path docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md -WP14` | 0 | 16/16 heading · 23/23 BR có test · TC-01…TC-68 · v0.15 |
| `check-agent-artifact.ps1 -Kind docreview` (`SHP-003-docreview` vòng 3, `SHP-003-arch-docreview` vòng 2, `SAL-003-cr1-docreview`) | 0 ×3 | `DOC-OK`: SRS 0 P1 · 0 P2 · 17 P3; arch 0 P1 · 0 P2 · 2 P3; CR-1 `SAL-003` 0 P1 · 1 P2 (nợ có sẵn) · 4 P3 |
| `check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` | 0 | DẠT (241 dòng; `D-624`…`D-633`) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 tham chiếu chết |
| `npm --prefix tools run check:mermaid` | 0 | 215 khối, 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | 49/49 pass |

Việc đã làm (nhánh, 4 commit tài liệu `455157b8`, `ca1211d0`, `f449a0e3`, `5f187de0` + commit đóng phiên):
- **F1 `ba`:** `shp-003` v0.11 → **v0.15** — `D-599` (đổi COD về 0 luôn `PendingApproval`), `D-624` (trần trước ngưỡng), `D-625` (số mới = số cũ ⇒ `0308`, kiểm trong `xuLy`), S1–S13 của arch, `D-626`…`D-630`, thứ tự kiểm mới (khoá → tra phát lại → `0302` → `0304` → `0308` → duyệt → INSERT).
- **F2 `arch`:** `docs/features/shipping/SHP-003-arch.md` (3 vòng): 2 bảng + 1 cột, một migration expand-only, 5 lát `W28-2a`…`W28-2f` (`W28-2b` tách `2b1`/`2b2`), 1 `ProjectReference` Sales → ShippingHub.Application.Contracts.
- **F1b/F2b `docrev`:** 3 vòng SRS, 2 vòng arch, 1 vòng CR-1.
- **CR-1 `SAL-003` §7.5:** `Order.CapNhatCodTheoVanDon` + mã `eCommerce:Order:0013` — `D-626`; tạm duyệt M2 `D-632` ở `docs/bien-ban-tam-duyet-gd3-wp28-2026-12-22.md` (tạo phiên này).
- Đồng bộ dòng #6 `docs/bien-ban-tam-duyet-gd3-a-2026-11-22.md` (ô DOCREV vòng 3, ghi phần đổi chờ người ký).

## 2. Chưa xong / cắt giữa

`W28-1` **chưa `done`**: G2 của `SHP-003-arch` thuộc mã đỏ cứng — `decider` trả `CHUYEN_NGUOI` (`D-631`, `ĐỀ XUẤT`). Việc còn lại **trước khi trình người ký** (sửa sau khi đã ký làm chữ ký vô hiệu):

| # | Việc | Vai |
|---|---|---|
| 1 | P3 SRS #26 (`§6.2 0309` còn "UPDATE … WHERE"), #29 (Q17 §15.1 còn "bước 2"), #30 (sơ đồ §4.1: INSERT sau `end`, thiếu bước giành khoá), #31 (thêm ca `TC-62` (e) ghép đủ trần + số không đổi ⇒ `0304`) | `ba` |
| 2 | P3 arch #13 (`§3.6 0308` "đầu bước 3" ⇒ 9 (e)), #14 (`§2.2 CodApprovalPolicy` "trần → ngưỡng") | `arch` |
| 3 | P3 CR-1 `SAL-003` #2 (map Host `0013` ⇒ `409` + ca test, theo `D-626` (3)), #3, #4, #5; thêm dòng `SAL-003-Q8` `Open` vào `sal-003` §15.1 (`D-633`) | `ba` |
| 4 | DOCREV kiểm nhanh phần vừa đổi → commit → lấy SHA trình người | `docrev` |

## 3. Migration đã áp

Không có (0 migration, không `pg_dump`).

## 4. Quyết định mới

| D-xx | Trạng thái | Nội dung |
|---|---|---|
| `D-624` | `TẠM CHỐT (DEC)` | trần số lần/ngày kiểm trước ngưỡng, kể cả đổi về 0 ⇒ vượt trần vẫn `0304` |
| `D-625` | `TẠM CHỐT (DEC)` | số mới = số cũ (`QuyDong`) ⇒ `0308`, kiểm đầu bước 3 trong `xuLy` |
| `D-626`…`D-630` | `TẠM CHỐT (DEC)` | AQ1 handler Sales + hàm Order **làm trong WP-28** (lát `W28-2f`; khác khuyến nghị ARCH, giữ DoD §14.3 người đã ký) · AQ2 `CodLineMatchedEto` sang WP-29 · AQ3 4 ETO là `INotificationEvent` · AQ5 quét bù `ShpCodRecords` · AQ6 không adapter mô phỏng (AQ4 theo `D-504` + `D-515` (1), không dòng mới) |
| `D-631` | `ĐỀ XUẤT (DEC)` | G2 `SHP-003-arch` + phần đổi SRS ngoài `D-599` cần **người** ký |
| `D-632` | `TẠM CHỐT (DEC)` | tạm duyệt có điều kiện CR-1 `SAL-003` (ngoài danh sách đỏ) |
| `D-633` | `TẠM CHỐT (DEC)` | nợ `SAL-003-Q8` (`check-feature-doc` đỏ sẵn có của `sal-003`): ghi nợ có mã, trả ở `W30-1` |

Không có quyết định của người trong phiên này.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | **Người ký G2** `SHP-003-arch` + phần đổi SRS v0.12→v0.15 ngoài `D-599` (`D-624`…`D-630`) — một dòng "Đã duyệt" gắn SHA trong biên bản người mới `docs/bien-ban-duyet-gd3-3-wp28-<ngày>.md` (khuôn `bien-ban-duyet-gd3-3-2026-12-22.md`); hoặc mở hàng `thao-luan` kiểu `D-318` | người · trước `W28-2` |
| 2 | Thêm hàng 👤 `W28-n` (người ký G2) giữa `W28-1` và `W28-2` trong `agents/state/phien-gd3-3.json` rồi `PH sync`; **không chạy lát `W28-2` nào, kể cả `W28-2a`** (G2 quyết schema; probe `Code` vẫn exit 0 vì không đọc G2) | ORCH phiên sau |
| 3 | Nợ QA `D-622` (3): chế độ `Code` của probe nên đọc G2 mã đỏ từ `bien-ban-duyet-gd3-*.md` | `qa` · người chọn |
| 4 | `W30-1` trả `SAL-003-Q8` + CR Q17; DoD thêm `check-feature-doc -WP14` `sal-003` exit 0 | `W30-1` |
| 5 | Trước release: lô M4 `D-562`…`D-590`, `D-624`…`D-633`; Q1–Q4, Q9 chờ nhà cung cấp; đường bắt kịp consumer Sales (`D-626` (4)) | người + kế toán |
| 6 | Tối đa 2 vòng/vai đã vượt ở `ba` (4 vòng) vì mỗi vòng do DOCREV/DEC sinh việc mới; vai `arch`/`docrev` chạm trần lượt 1 lần (phải nhắc ghi tệp) | ORCH |

**Chờ người (gom một lần):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Ký G2 `SHP-003-arch` + phần đổi SRS ngoài `D-599` (kèm chuẩn y `D-624`…`D-630` nếu muốn)? | **Ký** một dòng "Đã duyệt" gắn SHA sau khi §2 xong (2 DOCREV 0 P1 · 0 P2; không đổi hành vi tiền so với chữ ký 22/12; migration chỉ thêm; 1 `ProjectReference`; không adapter mô phỏng) | Hoàn tất P3 §2 (phiên sau) | dán sau `/chay-phien-code chuoi=gd3-3`: "đã ký G2 SHP-003 ở <tệp>, SHA <sha>" |
| 2 | `D-626` làm handler Sales trong WP-28 (không hoãn) có ổn không? Hoãn thì phải sửa DoD §14.3 đã ký | **Giữ `D-626`** | `D-626` đã ghi | dán quyết định |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W28-1` (tài liệu DOC-OK, còn P3 §2 + chờ người ký G2) → mở lại `W28-1`.**

- `PH start -Id W28-1`; làm §2 (BA → ARCH → BA SAL-003 → DOCREV), commit, ghi SHA.
- Nếu người đã ký G2 (kèm tệp biên bản): `PH done -Id W28-1 -Evidence …`; thêm hàng 👤 `W28-n` đã `done` hoặc đặt trước khi mở `W28-2`.
- Nếu người chưa ký: giữ `W28-1` `dodang`, không mở `W28-2`; `PH next` sẽ chuyển sang việc khác của chuỗi nếu có hàng không phụ thuộc `W28-1` (không có: `W30`–`W34` đều phụ thuộc `W28-5`).

Khối câu mở phiên (đúng một):

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

Nhánh `feat/gd3-wp28-cod`; mã cuối: xem `git log -1` (commit đóng `N285`). Đẩy lên `origin/feat/gd3-wp28-cod`; **không** fast-forward vào `tich-hop/gd3-3` (hàng chưa xong), không PR, không `main`, không sửa `.github/**`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| `ba` | 4 (1 spawn + 3 tiếp) | v0.11 → v0.15 + CR-1 `SAL-003` |
| `arch` | 3 | lượt đầu chạm trần 30 lượt chưa ghi tệp; nhắc ghi ⇒ xong |
| `docrev` | 4 | vòng 1, vòng 2 (arch + SRS), vòng 3 + CR-1 (chạm trần 60 lượt, nhắc ghi phần C) |
| `decider` | 4 | `D-624`, `D-625`, `D-626`…`D-630`, `D-631`…`D-633` |
| `be` · `fe` · `qa` · `rev` · `ops` | 0 | chưa tới bước |

Cảnh báo ghi ngoài vùng: 0 lọt (hook báo 2 lần "thiếu tệp" do khoá artifact khai nhiều đường dẫn nối bằng `;`/`+` — tệp đều có thật). `decider` không ghi được biên bản tạm duyệt (ngoài vùng) ⇒ ORCH tạo. Hạn mức `/usage`: chưa đo.
