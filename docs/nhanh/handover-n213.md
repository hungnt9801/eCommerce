# Handover N213 — WP-19 / hàng `W19-1` (chuỗi `gd3-2`) — XONG F0–F2b của `ADDR-003`

> Phiên `N213` · chuỗi `gd3-2` · WP-19 · hàng `W19-1` (`loai=code`, bước `F0-F2b`) · nhánh `feat/gd3-wp19-chuan-hoa-dia-chi`
> (nhánh tích hợp `tich-hop/gd3-2` = `1bd9596`) · ngày 11/12/2026. **0** tệp `.cs` · **0** migration.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline mở phiên | build **0 error**, 9 warning · unit **2719/2719** · hook **49/49** · link PASS · probe cổng tài liệu WP-19 exit 0 | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `node --test .claude/hooks/test/hooks.test.mjs` · `kiem-link-tai-lieu.ps1` · `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-19` |
| F2 thiết kế | `docs/features/address/ADDR-003-arch.md` (mới): 4 bảng mới, 1 migration chỉ thêm, 7 lát BE `S1`→`S7`, FE màn §10.1 + §10.3 | vai `arch` |
| F1 sửa SRS | áp `D-455`…`D-462` + chỗ lệch do `arch` nêu; thêm `TC-48`…`TC-51`; `check-feature-doc -WP14` DAT (16/16 mục, 17/17 BR có test) | vai `ba` |
| F1b/F2b kiểm tài liệu | SRS **`DOC-OK`** 0 P1 · 0 P2 · 27 P3 · arch **`DOC-OK`** 0 P1 · 0 P2 · 0 P3 (lượt 1 của arch có 2 P2, đã vá và kiểm lại) | `docs/reviews/ADDR-003-docreview.md` · `docs/reviews/ADDR-003-arch-docreview.md` · `check-agent-artifact -Kind docreview` DAT cả hai |
| G1/G2 (M2) | `D-463` tạm duyệt SRS + arch ở bản `34ffd2b`, **trừ** PII `freeText`; dòng 3 biên bản tạm duyệt đợt A đã cập nhật | `docs/bien-ban-tam-duyet-gd3-a-2026-11-22.md` · probe exit 0 |
| Cổng G3 | `kiem-tat-ca.ps1` **exit 0**: unit **2719/2719** · integration **195/195** · DB **25/25** bất biến · tự kiểm cổng **76/76** · mermaid 215 khối, 0 lỗi | đo trên **worktree sạch** tại `4f1c31f` (đã dọn) |

**Hai bước bỏ qua trong cổng:** `pnpm build` ("BỎ QUA ĐỎ" `D-335`, `EPERM .next/standalone` trên Windows, CI Linux đo thật) · E2E có phiên (cổng nhẹ, cần `-DayDu`).

**Cổng đỏ ở checkout chính (đã giải thích, không phải mã sai):** lần 1 `OPENAPI DRIFT` do `schema.d.ts` CRLF↔LF (`git diff` rỗng);
lần 2 tự kiểm cổng 74/76 do ba launcher gitignored (`Y1`) và CRLF ở ca `B2`. Đo lại trên worktree sạch: 76/76.

## 2. Chưa xong / cắt giữa

Không có. Không stash, không phần đỏ.

## 3. Migration đã áp

**Không có** (chỉ thiết kế). Migration `Add_Addr003_ChuanHoaDiaChi` thuộc lát `S2` của `W19-2`.

## 4. Quyết định mới

Cả chín là **TẠM CHỐT (DEC)**, chờ người xem lại; `check-agent-artifact.ps1 -Kind decision` DAT (159 dòng). **0** `D-xx` người chốt.

| D-xx | Nội dung ngắn |
|---|---|
| `D-455` | `Address.Application` tham chiếu `Messaging.Domain`, **chỉ** namespace `eCommerce.Messaging.Idempotency` |
| `D-456` | bỏ dấu bằng C#; hoãn `unaccent`/`pg_trgm`/`NameNormalized` |
| `D-457` | job soát lại: ETO + worker quét **mọi** lô `Applied`, không cửa sổ ngày |
| `D-458` | ứng viên cấp tỉnh: CSKH chọn xã (`ChosenProvinceCode`) |
| `D-459` | hoãn màn xem trước số địa chỉ phải soát lại (nợ có chủ, trước đường nạp production) |
| `D-460` | job lấy tenant bằng `DISTINCT TenantId` trên ledger |
| `D-461` | mã `0312` (409) / `0313` (500), `GetUnitMappingImportsAsync`, `AddressCandidateDto.Level` |
| `D-462` | `WardCode`/`WardName` của ứng viên là `string?`, `null` khi cấp tỉnh |
| `D-463` | tạm duyệt G1 (SRS) + G2 (arch) |

## 5. Nợ / rủi ro

1. **`W19-2` có lẽ không vừa một phiên:** bảy lát `S1`→`S7` của arch §7.1 cộng khoảng 3.000 dòng chưa kể test. Làm theo thứ tự, cắt ở điểm xanh giữa hai lát, `phien.ps1 dodang`; migration nằm **chỉ** ở `S2`.
2. **27 P3** của SRS (chủ `ba`/`be` WP-19): sửa hoặc ghi nợ có chủ trước `dong-wp`. Sửa SRS hoặc arch mà không qua DOCREV thì tạm duyệt `D-463` **mất hiệu lực**; **chưa có cổng máy** cho điều này — `qa`/`rev` so `git diff 34ffd2b` của hai tệp.
3. SRS thiếu một dòng §15.4 cho lượt sửa cuối (chủ `ba`).
4. Chưa kiểm (arch ghi rõ): cấu hình outbox của Host · tiền tố route `/api/app` hay `/api/v1` (`be` in bằng `tools/route-check.ps1`).
5. Phần ghi chú của `D-455` dẫn sai tiền lệ "`DependsOn` như `Sales.Application`"; arch đã bỏ gợi ý đó, thiết kế theo arch §2.
6. PII `freeText` (R3-5, Q21) **chặn release**; không code đường xoá. Nguồn file ĐVHC production (`D-93`, R3-7) chờ người — dùng giả lập.
7. Nợ còn từ `N211` §5: `docs/tests/WEB-001-testplan.md` ghi `TC-23` Linux "chưa đo" (chủ `qa`, trước merge `main`); `docs/ops/UI-52-deploy.md` §5.1 (chủ `ops`).
8. Thư mục `D:/Projects/Tools/eCommerce-g6-n124` là worktree cũ của phiên trước, vẫn còn; phiên này không đụng.

**Chờ người** (không chặn; phiên này **không** sinh câu mới, hai câu dưới còn từ `N211`):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Mở PR nháp `tich-hop/gd3-2` → `main` để CI chạy trên nhánh tích hợp? | **Có** — cầu dao CI của M3 | chạy tiếp `W19-1` | tự mở PR nháp trên GitHub |
| 2 | Cho thêm bước `actions/upload-artifact` cho `apps/admin-web/e2e/visual/.run/test-results` khi CI đỏ? | **Có** | không cần ở phiên này | tự sửa `ci.yml` trên `main`, hoặc trả lời sau `/chay-phien-code chuoi=gd3-2` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-19 → mở lại WP-19.**

- Hàng `W19-2` (`loai=code`, bước F3 BE) trên nhánh `feat/gd3-wp19-chuan-hoa-dia-chi`.
- Điều kiện vào: `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-19` exit 0.
- Đề bài `be`: arch §7.1, bắt đầu `S1`; `pg_dump` trước khi áp migration ở `S2`.

```text
Trạng thái phiên: DỞ DANG WP-19 → mở lại WP-19.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp19-chuan-hoa-dia-chi`: đã push (nguồn sự thật `git log -1`).
- `tich-hop/gd3-2`: không đổi (`1bd9596`) — chỉ đẩy vào ở `dong-wp`.
- **Không** mở PR, **không** merge `main`.

**Hàng rào agent**

| Vai | Lượt gọi | Ghi chú |
|---|---:|---|
| `arch` | 4 | lượt đầu chạm trần 30 turn chưa có báo cáo, gọi tiếp để ghi · áp `D-455`…`D-462` · vá 2 P2 |
| `ba` | 3 | áp quyết định · áp `D-462` · vá khớp arch |
| `docrev` | 2 | arch + SRS, lượt 2 đạt 0 P2 |
| `decider` | 3 | `D-455`…`D-461` · `D-462` · `D-463` |

Hook báo "thiếu khối JSON cuối" cho `decider` một lần dù báo cáo ORCH nhận được có khối JSON (giới hạn đã ghi ở `.claude/scopes.json`). Hạn mức: chưa đo.
