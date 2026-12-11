# Handover N212 — WP-19 / hàng `W19-0` (chuỗi `gd3-2`) — XONG cổng tài liệu `ADDR-003`

> Phiên `N212` · chuỗi `gd3-2` · WP-19 · hàng `W19-0` (`loai=doc-gate`, bước `D-107 ②: P2 #1, #2`) · nhánh `feat/gd3-wp19-chuan-hoa-dia-chi`
> (cắt từ đỉnh `origin/tich-hop/gd3-2` = `1bd9596`) · ngày 11/12/2026. **0** tệp `.cs` · **0** migration.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Lệnh / nguồn |
|---|---|---|
| Baseline và đo lại lúc đóng | build **0 error**, 9 warning · unit **2719/2719** · hook **49/49** · mermaid 215 khối, 0 lỗi · link PASS | `dotnet build eCommerce.slnx --no-incremental` · `dotnet test test/eCommerce.Tests --no-build` · `node --test .claude/hooks/test/hooks.test.mjs` · `npm --prefix tools run check:mermaid` · `kiem-link-tai-lieu.ps1` |
| BA sửa P2 #1 (`D-107` ②) + #2 (TC-36), kèm P3 #3 | luật "dòng gốc" cho ba vế của §3.1 hàng 7; TC-36 xoá có commit + đối chứng | `docs/features/address/addr-003-chuan-hoa-dia-chi-3-cap-2-cap.md` |
| Hai câu hỏi mới | Q24 → `D-452`, Q25 → `D-453` | `docs/nhanh/decisions.md` |
| DOCREV lượt 1 | `DOC-OK`, 0 P1 · **1 P2 mới** (dòng quyết định review chưa đặc tả `InputSnapshot`/`From*`) · 40 P3 | vai `docrev` |
| BA vá P2 mới + 4 P3 do lượt sửa sinh ra, DOCREV lượt 2 | **`DOC-OK`, 0 P1 · 0 P2 · 37 P3** · `check-agent-artifact -Kind docreview` DAT · `check-feature-doc -WP14` DAT (17/17 BR có test, 12 câu `Open`) | `docs/reviews/ADDR-003-docreview.md` |
| Tạm duyệt (M2) | `D-454`; dòng 3 biên bản đợt A "Chưa" → "Tạm duyệt có điều kiện" (đợt A **5/9**); ô cổng tài liệu `07` §WP-19; `docs/features/README.md` §2 | `docs/bien-ban-tam-duyet-gd3-a-2026-11-22.md` |
| Cổng code | `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-19` **exit 0** | ORCH chạy |

## 2. Chưa xong / cắt giữa

Không có. Không stash, không phần đỏ.

## 3. Migration đã áp

**Không có** (phiên thuần tài liệu).

## 4. Quyết định mới

Cả ba là **TẠM CHỐT (DEC)**, chờ người xem lại; `check-agent-artifact.ps1 -Kind decision` DAT (159 dòng). **0** `D-xx` người chốt.

- `D-452` — dòng soát lại chép từ dòng gốc **mới nhất trong tập đã khớp vế thắng** (không phải mọi dòng của địa chỉ).
- `D-453` — ledger thêm `SourceLedgerId` + `HasFreeText` và một CHECK; bảng chưa có trong code nên không cần backfill.
- `D-454` — tạm duyệt phần thiết kế `ADDR-003`, **trừ** PII `freeText`; không merge `main`.

## 5. Nợ / rủi ro

1. **37 P3** của `ADDR-003` (chủ: `ba`/`be` của WP-19): theo `D-454`, sửa cùng PR hoặc ghi nợ có chủ trước `dong-wp`. Sửa tài liệu thì phải qua DOCREV, nếu không tạm duyệt mất hiệu lực.
2. Hai P3 nên đưa vào đề bài `arch`/`be` ngay ở `W19-1`:
   - Danh sách cột chép sang dòng quyết định (hàng 5, §5.2) thiếu `MappingImportId`; để trống thì job soát lại có thể bỏ sót địa chỉ đã xác nhận.
   - CHECK `RawText`/`StreetLine` **nhận chuỗi rỗng** (đo trên PG 17.12 trong `BEGIN…ROLLBACK`), nên `HasFreeText` có thể luôn `true`.
3. PII `freeText` (`D-101`/`D-105`/Q21, R3-5) **chặn release**; WP-19 không code đường xoá. Chưa có cổng máy chặn việc này — giao `qa`/`rev` kiểm diff.
4. Nguồn file ĐVHC production (`ADDR-003` Q2, `D-93`, R3-7): chờ người; code dùng giả lập.
5. Nợ còn nguyên từ `N211` §5: `docs/tests/WEB-001-testplan.md` còn ghi `TC-23` Linux "chưa đo" (chủ `qa`, trước merge `main`); `docs/ops/UI-52-deploy.md` §5.1 (chủ `ops`).
6. Hook báo vai `ba` "thiếu khối JSON cuối" hai lần; báo cáo ORCH nhận được có khối JSON. Đây là giới hạn đã ghi ở `.claude/scopes.json`, không chặn.

**Chờ người** (không chặn; phiên này **không** sinh câu mới, hai câu dưới còn từ `N211`):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Mở PR nháp `tich-hop/gd3-2` → `main` để CI chạy trên nhánh tích hợp? (`gh pr list` ngày 11/12/2026: chưa có) | **Có** — cầu dao CI của M3 | chạy tiếp `W19-0` | tự mở PR nháp trên GitHub |
| 2 | Cho thêm bước `actions/upload-artifact` cho `apps/admin-web/e2e/visual/.run/test-results` khi CI đỏ? | **Có** | không cần ở phiên này | tự sửa `ci.yml` trên `main`, hoặc trả lời sau `/chay-phien-code chuoi=gd3-2` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-19 → mở lại WP-19.**

- Hàng `W19-1` (`loai=code`, bước `F0-F2b`) trên nhánh `feat/gd3-wp19-chuan-hoa-dia-chi`.
- Điều kiện vào: `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-19` exit 0.
- Đưa hai P3 ở §5 mục 2 vào đề bài `arch`.

```text
Trạng thái phiên: DỞ DANG WP-19 → mở lại WP-19.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp19-chuan-hoa-dia-chi`: đã push (nguồn sự thật `git log -1`).
- `tich-hop/gd3-2`: không đổi trong phiên (`1bd9596`) — chỉ đẩy vào ở `dong-wp`.
- **Không** mở PR, **không** merge `main`.

**Hàng rào agent**

| Vai | Lượt | Ghi chú |
|---|---:|---|
| `ba` | 3 | sửa P2 · áp `D-452`/`D-453` · vá P2 mới |
| `docrev` | 2 | `DOC-OK` cả hai lượt |
| `decider` | 3 | `D-452`, `D-453`, `D-454` |

Cảnh báo ghi ngoài vùng: **0**. Biên bản tạm duyệt và `07` do ORCH ghi theo nội dung `decider` trả (ngoài vùng ghi của `decider`). Hạn mức: chưa đo.
