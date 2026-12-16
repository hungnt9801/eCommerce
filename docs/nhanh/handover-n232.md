# Handover N232 — WP-20 / hàng `W20-0` (chuỗi `gd3-2`) — cổng tài liệu `SHP-001` **XONG** (`DOC-OK`, 0 P1 · 0 P2), tạm duyệt `D-513`

> Phiên `N232` · chuỗi `gd3-2` · WP-20 · hàng `W20-0` (`loai=doc-gate`, vai ORCH · ba · docrev · decider) · nhánh `feat/gd3-wp20-ghn` (cắt từ đỉnh `origin/tich-hop/gd3-2` = `839081f5`) · ngày 13/12/2026.
> WP thuần tài liệu: 0 tệp `.cs`, 0 migration. Chưa commit/push lúc viết (xem mục 7).

## 1. Đã xong — việc + số đo

| Lệnh (ORCH tự chạy lại, không tin số vai báo) | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-2 check` (đầu phiên) | 0 | bảng khớp registry |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` (baseline và cuối phiên) | 0 | PASS — 0 tham chiếu chết |
| `npm --prefix tools run check:mermaid` (baseline và cuối phiên) | 0 | 215 khối · 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | 49/49 pass |
| `pwsh -File tools/agents/check-feature-doc.ps1 -Path docs/features/shipping/shp-001-… -WP14` | 0 | 16/16 mục · **27/27 BR có TC** · mục đối chiếu Nhanh ở dòng 1361 · `grep -c '^| \*\*TC-'` = **67** (cũ: 24 BR / 57 TC) |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/SHP-001-docreview.md` | 0 | `DOC-OK` · P1=0 · P2=0 (25 P3) |
| `pwsh -File tools/agents/check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` | 0 | 185 dòng kiểm — `D-511`/`D-512`/`D-513` đạt |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-20` | 0 | XANH — mọi mã của WP-20 `Tạm duyệt` |

Việc làm: `shp-001` **v0.5.4 → v0.5.7** (BA, 3 lượt):
- **P2 #45** (khoá cache không phân cách): quy tắc 3 bước ở §6.1 — chuẩn hoá một instance, mã hoá tiền tố độ dài từng trường (`null` ghi `-`, giá trị `{n}:{v}`), khoá = `shipping:fee-estimate:v1:` + SHA-256; **TC-58** (2 ca va của docreview ⇒ provider giả bị gọi 2 lần), TC-56 (b)(c) (đóng luôn P3 #42).
- **#47**: F13 (§15.2) — một `IShipmentAppService` duy nhất; `shp-004:243` đã khớp.
- **Nợ `D-129`** (record `CarrierFeeResult` + bất biến, BR-025, TC-59/60) · **`D-130`** (Pha 3 `Business`/`Configuration` ⇒ `SubmitFailed` + `Rejected`, giữ `FailureCode` adapter; BR-026; TC-61…63) · **`D-131`** (request dựng xong dưới khoá **trước** `Submitting`; BR-027; TC-64…66) · **`D-512`** (mã `0113`, TC-67).
- **P2 #49** (DOCREV vòng 2): ca "hãng trả `Success = true` mà không có mã vận đơn" ⇒ Pha 3 ghi `SubmitFailed` + attempt **`TransientFailure`** + `0103`, NÉM **sau** commit (không `Rejected` để khỏi mở `Generation + 1` khi hãng đã báo thành công). **P2 #50**: tách dòng TC-60/TC-61 bị dính.
- DOCREV: vòng 2 (v0.5.6) `DOC-OK` 0 P1 · 2 P2 ⇒ BA sửa ⇒ **vòng kiểm nhanh v0.5.7 `DOC-OK` 0 P1 · 0 P2 · 25 P3**.
- SHP-004 P2 #1 (`CarrierFeeResult` chưa khai ở `shp-001` §6.1) **đã đóng phía SHP-001**; không sửa `shp-004` (dòng SHP-004 vẫn **Chưa**, chờ GHTK Q1 — `chuỗi gd3-3`).

## 2. Chưa xong / cắt giữa

Không có. Hàng `W20-0` đạt DoD. Ngoài hàng này: không còn việc dở trong cây làm việc (tệp `docs/ops/UI-52-deploy.md.n218-khong-dung` là untracked có từ trước phiên — không đụng).

## 3. Migration đã áp

Không có (WP thuần tài liệu).

## 4. Quyết định mới

| D-xx | Trạng thái | Nội dung |
|---|---|---|
| `D-511` | **ĐỀ XUẤT (DEC) — chờ người** | `SHP-001-Q21`: job thử lại `SubmitFailed` khi lỗi tất định. Khuyến nghị **(a′)** (vị từ duy nhất "có ≥ 1 attempt **và mọi** attempt `Rejected`", không phải "attempt cuối") nới vế "đã vượt trần (E5)" của `D-109` (4) — dòng **ĐÃ CHỐT (người)** nên DEC chỉ đề xuất. Tài liệu/code giữ **(b)** tới khi người trả lời. |
| `D-512` | TẠM CHỐT (DEC) | `SHP-001-Q22`: lỗi tạm thời của GHN dùng mã mới `eCommerce:Shipping:0113` (`HangKhongPhanHoi`, tên tạm, HTTP 502), không dùng chung `0404` của SHP-004 (`D-114`). Cách lùi: sửa §6.3/TC-56/TC-60/TC-67 (một commit; chưa có code). |
| `D-513` | TẠM CHỐT (DEC, uỷ quyền M2) | Điều kiện "trước WP code" của `D-141` cho `SHP-001` **đã đạt** ở v0.5.7 ⇒ tạm duyệt có điều kiện vẫn hiệu lực cho code WP-20 trên nhánh, gắn bản v0.5.7; dòng #4 của `docs/bien-ban-tam-duyet-gd3-a-2026-11-22.md` cập nhật (ORCH ghi, decider không có quyền ghi tệp này). **Không** phải biên bản người; `MergeMain`/`PrGop` vẫn đỏ tới khi người ký. |

## 5. Nợ / rủi ro

1. **Q21/`D-511` chờ người** (người trả lời Q21) — **hỏi trước `W20-5` (`dong-wp`)**. Trong lúc chờ: code **(b)**, nhưng đặt hàm `ShipmentAttempts.ChacChanHangChuaTao(attempts)` (vị từ chọn của job + vế guard #1) **ở MỘT chỗ** để chuyển (a′) chỉ sửa một vị từ + một vế guard + ca test (`be`, `W20-2`). QA viết sẵn ca (i)–(iii) của `D-511` `mustBeRedWhenViolated`.
2. **Điều kiện "SRS đổi không qua DOCREV" chưa có cổng máy** — trước `dong-wp` `W20-5`: `git diff <commit bản gắn v0.5.7> -- docs/features/shipping/shp-001-…md` phải rỗng hoặc có docreview mới hơn (chủ nợ: `qa`/`rev`).
3. **25 P3** còn mở trong `SHP-001-docreview.md` (gồm #59: câu "Vi phạm ⇒ TC-61…63 đỏ" của BR-026 chưa kèm TC-12; **#60**: §7.1 `ShipmentCreationFailedEto` mang `FailureKind = None` trong ca "thành công không mã" trong khi attempt là `TransientFailure` — đề nghị ETO mang `Transient` hoặc ghi consumer phân loại theo `FailureCode`) — sửa hoặc ghi nợ có chủ trước `dong-wp` (chủ: `be`/`ba`).
4. **BA tự điền chỗ D-130 bỏ trống (#49)** (attempt `TransientFailure`) — nhất quán `D-109` (4)/`D-131`/BR-027/`D-511`, nhưng chưa có dòng `D-xx` riêng; chuyển decider nếu muốn chính thức (lùi = sửa tài liệu).
5. `D-232` (WP-18, `ICarrierAddressResolver` đường Guid `D-89`) mới hơn `shp-001`; BA thấy nó chạm cửa Guid chứ không chạm cửa mã `D-110` mà `SHP-001` dùng ⇒ **chưa áp**; `arch` (`W20-1`) rà khi chạm hợp đồng liên module. Docrev ghi `TraNguoc` (`CarrierAddressMappingResolver.cs:121-197`) ném thêm `0505`/`0510`.
6. Sandbox GHN + OTP (R3-2) do chủ dự án (`W20-0n` đã ✅ theo bảng); API production **cấm** (M5); TTL 300 s (`D-116`) xem lại trước release. `ShippingHub` chưa có code (codegraph: 0 ký hiệu) ⇒ mọi mô tả là kế hoạch.
7. Cảnh báo hàng rào cho BA (3 dòng `canh-bao.jsonl`): chỉ **"thiếu khối JSON cuối"** do kênh hand-back (`len 0`, báo cáo có đủ khối JSON); `ngoaiVung = []` ở cả 3 dòng.

**Chờ người (gom một lần):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | `SHP-001-Q21`/`D-511`: nới `D-109` (4) — job không nhặt `SubmitFailed` khi **mọi** attempt `Rejected`, và §3.2 #1 cho `Generation + 1` dù chưa vượt trần? | **(a′)** (xem §4) | Tài liệu + code theo (b); vị từ đặt một chỗ để đổi rẻ | Dán sau `/chay-phien-code chuoi=gd3-2`: "D-511: duyệt (a′)" hoặc "D-511: giữ (b)" |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W20-0` → mở `W20-1` (F0–F2b: ARCH thiết kế liên module `ShippingHub` mới + G1/G2 theo M2).**

- `W20-1` là hàng `code`: điều kiện vào `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-20` đã exit 0; `arch` rà `D-232` (mục 5 #5) và hợp đồng `IShipmentAppService`/`CarrierFeeResult`; `be` (`W20-2`) đặt `ChacChanHangChuaTao` ở một chỗ (mục 5 #1).
- Nếu `PH next` trả hàng 👤 / chỉ còn việc của người ⇒ in bảng chờ người, dừng.

```text
Trạng thái phiên: XONG W20-0 → chạy hàng kế của chuỗi (PH next).
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp20-ghn` (theo dõi `origin/tich-hop/gd3-2` lúc cắt) · cơ sở `839081f5` · commit đóng phiên (SRS v0.5.7 + docreview + biên bản + `decisions` + hàng đợi + bảng + handover + `07`) — nguồn sự thật `git log -1`.
- Push nhánh WP `origin/feat/gd3-wp20-ghn` (lần đầu `-u`). **Không** đẩy `tich-hop/gd3-2` (chỉ ở hàng `dong-wp`), **không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên này) | Ghi chú |
|---|---|---|
| `ba` | 1 agent, 3 lượt (`SendMessage` 2) | 3 cảnh báo `canh-bao.jsonl` = thiếu khối JSON cuối (kênh hand-back), 0 ghi ngoài vùng |
| `docrev` | 1 agent, 2 lượt (vòng 2 + kiểm nhanh) | vòng 1: `DOC-OK` 0 P1 · 2 P2 ⇒ BA sửa ⇒ kiểm nhanh `DOC-OK` 0 P2 |
| `decider` | 3 agent (Q21 ⇒ `D-511`, Q22 ⇒ `D-512`, M2 ⇒ `D-513`) | gọi tuần tự, không trùng số `D-xx` |
| ORCH | — | `PH`, kiểm lại mọi lệnh DoD, ghi dòng #4 + tóm tắt/lùi của biên bản tạm duyệt đợt A theo nội dung decider |

Số lần chặn dừng: 0. Ngoài vùng lọt: **0**. Hạn mức `/usage`: chưa đo.
