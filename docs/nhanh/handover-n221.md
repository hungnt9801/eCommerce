# Handover N221 — WP-31 / hàng `W31-0` (chuỗi `gd3-2`) — cổng tài liệu `LOY-001`: tạm duyệt có điều kiện `D-489`

> Phiên `N221` · chuỗi `gd3-2` · WP-31 · hàng `W31-0` (`loai=doc-gate`, vai ba · docrev · decider) · nhánh `feat/gd3-wp31-diem-thuong`
> (cắt từ `origin/tich-hop/gd3-2` = `3da19e7`) · ngày 12/12/2026.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Commit |
|---|---|---|
| Baseline mở phiên (hàng thuần tài liệu) | `kiem-link-tai-lieu.ps1` exit 0 — PASS, 1600 link, 0 tham chiếu chết · `npm --prefix tools run check:mermaid` exit 0 — 215 khối, 0 lỗi · `node --test .claude/hooks/test/hooks.test.mjs` exit 0 — **49/49** · build/test **bỏ qua có lý do**: hàng `doc-gate` 0 `.cs` | — |
| BA (2 lượt, `sua-theo-docreview`) | Đóng **P2 §11**: danh sách unique `LoyRedemptions` có đủ **5** chỉ mục, thêm `(TenantId, RetailBillId) WHERE RetailBillId IS NOT NULL` và `(TenantId, OrderId) WHERE OrderId IS NOT NULL`, cùng `NULLS NOT DISTINCT` (khớp §5.2 hàng 4, `D-168` (4)); đóng P3 §7.1 "6 → 7 biên vào"; P3 trích `PosDtos.cs`: mọi chỗ nay `:119` `PointsUsed` · `:122` `PointsEarned` (`CreateRetailBillDto`) · `:312` `PointsReversed` (`CreateRetailReturnDto`) — số dòng lấy bằng `codegraph_explore`. Lượt 2 đồng bộ 4 chỗ trích cũ ở §7.0/§15.1/§15.2/bảng Đối chiếu (BA tự phát hiện). `check-feature-doc.ps1 -WP14` exit 0 (ORCH chạy lại hai lần): 16/16 mục, 24/24 BR có test, mục đối chiếu Nhanh dòng 925. Diff `loy-001`: 11 ins / 11 del | commit đóng phiên |
| DOCREV vòng 5 (kiểm nhanh, ngữ cảnh sạch) | `DOC-OK` · **0 P1 · 0 P2 · 2 P3** · `check-agent-artifact.ps1 -Kind docreview` exit 0 · xác nhận P2 #1 + P3 #2/#3 vòng 4 đã đóng, 3 số dòng `PosDtos.cs` khớp code (`graph: codegraph_explore …`) | commit đóng phiên |
| `decider` (M2) | `TAM_CHOT` — **`D-489`**: tạm duyệt có điều kiện `LOY-001` để WP-31 code trên nhánh, kể cả `migrations add` bảng `Loy*`. Đường mở khoá `D-169` (3) đạt đủ 3 vế: người duyệt P13 (`W31-0n`, `a462390`) · BA đóng P2 §11 · DOCREV `DOC-OK` 0 P1/0 P2. `check-agent-artifact.ps1 -Kind decision` exit 0 (163 dòng). Không sửa `D-168` — đính chính số dòng ở `D-489` ①(3) | commit đóng phiên |
| ORCH ghi biên bản | `docs/bien-ban-tam-duyet-gd3-b-2026-11-24.md` dòng #3 `LOY-001` "Chưa" → **"Tạm duyệt có điều kiện"** + Tóm tắt **3/3** (0/3 chữ ký người) · `docs/agents/nhap-bien-ban-gd3-b.md` dòng 18/91 · `docs/agents/hang-doi-xem-lai.md` (decider) · `07` dòng WP-31 cột "Cổng tài liệu" (bỏ chữ "chưa" — probe cấm) + §13 một dòng | commit đóng phiên |
| **`probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-31`** | trước khi sửa `07`: **đỏ** exit 1 ("Cổng tài liệu của WP-31 chứa chữ 'chưa'"); sau: **xanh** exit 0 ("mọi mã của WP-31 đều 'Tạm duyệt' trong biên bản tạm duyệt") | commit đóng phiên |
| Kiểm cuối | `kiem-link-tai-lieu.ps1` exit 0 PASS · `check:mermaid` exit 0, 215 khối 0 lỗi | — |

Tệp đổi (đều `docs/**` hoặc `agents/state/**`): `docs/features/loyalty/loy-001-diem-thuong.md` · `docs/reviews/LOY-001-docreview.md` · `docs/nhanh/decisions.md` · `docs/nhanh/07-ke-hoach-trien-khai.md` · `docs/bien-ban-tam-duyet-gd3-b-2026-11-24.md` · `docs/agents/nhap-bien-ban-gd3-b.md` · `docs/agents/hang-doi-xem-lai.md` · `docs/agents/bang-phien-gd3-2.md` · `agents/state/phien-gd3-2.json` · tệp này. **0** tệp `.cs`, **0** migration.

## 2. Chưa xong / cắt giữa

Không. `W31-0` đạt DoD. Hai P3 vòng 5 **chưa sửa theo ý đồ** (`D-489` ngoại lệ hẹp, sửa cùng WP code, chỉ đúng hunk đó):
- P3 #1 — header dòng 11 vẫn v0.8 + thêm dòng lịch sử v0.9 ở §15.4.
- P3 #2 — một câu ở hàng `D-168` của bảng "Đối chiếu mô hình Nhanh" (dòng ~943) ghi rằng `D-168` (3) trích `PosDtos.cs:35,122`/`:285` là DTO đọc; đúng là `:119`/`:122`/`:312`.

Không stash, không tệp dở.

## 3. Migration đã áp

Không có (hàng thuần tài liệu). **Mốc cứng** trước `migrations add` bảng `Loy*` (hàng `W31-2`): `pg_dump` + 5 unique `NULLS NOT DISTINCT` theo §11.

## 4. Quyết định mới

| `D-xx` | Trạng thái | Nội dung |
|---|---|---|
| `D-489` | `TẠM CHỐT (DEC)` — uỷ quyền `D-114` M2 / `D-115`, `reviewBefore` = merge `main` (biên bản người ký) · release | Tạm duyệt có điều kiện `LOY-001`; mất hiệu lực nếu DOCREV `DOC-CHANGES` hoặc SRS đổi không qua DOCREV (ngoại lệ hẹp 2 P3). Chặn release (không chặn code): M4 kế toán `D-164…D-168` · Setting P1 `LOY-001-Q6` (trống = luôn cần duyệt) · P13 `Q3/Q4/Q5` `reviewBefore = release` · CR POS `D-168` merge trước/cùng migration Loyalty đầu tiên. ARCH WP-31 tạm duyệt riêng ở `W31-1` |

Không có `D-xx` chờ người.

## 5. Nợ / rủi ro

1. Hai P3 vòng 5 (§2) — chủ `be`/`ba` ở `W31-2`; ORCH soát `git diff -U0` SRS khi mở `W31-2`: hunk ngoài hai ngoại lệ mà không qua DOCREV ⇒ dừng.
2. **Điểm chặn release** (`D-489`): M4 kế toán · Setting P1 `Q6` · P13 `Q3/Q4/Q5` · CR POS `D-168`. Merge `main` còn cần biên bản **người** ký (`D-115` ⑤).
3. **Phụ thuộc chéo module** (`D-167`/`D-168`): CR `Pos` (cổng `ILoyaltyEarnGateway`, hiện POS gọi thẳng `ICustomerLedger` ở `RetailBillAppService.cs:262–268/323–329`, `RetailReturnAppService.cs:183–188`), `SAL-006` BR-023, `Customers` `KetQuaDaoKhach`, `ACC-001` `LoyaltyDiscount` — `arch` ở `W31-1` phải đưa vào thiết kế liên module.
4. Module `Loyalty` **chưa có** trong code ⇒ `TC-49`/`TC-52`/`TC-53`, trigger `LoyLedgerEntries_AppendOnly`, 5 unique là **kế hoạch**; chạy `NULLS NOT DISTINCT` trên PostgreSQL thật là DoD §14.3 (giao `qa` ở `W31-4`).
5. §11 hàng "Kiểm chứng" đòi test chèn trùng cho từng unique nhưng §14 chưa gán mã `TC` riêng (DOCREV ghi, ngoài mục đổi) — `qa` quyết lúc viết testplan.
6. Cảnh báo hàng rào "thiếu khối JSON cuối" cho `decider` `a85c3e879566c0be4` là **dương tính giả** — báo cáo có khối JSON; cảnh báo cũ của `ops` `a0d23405…` còn nguyên (đã ghi ở N220 §5).
7. Còn nguyên nợ `N220` §5 (`e2e-playwright` đỏ `next/font`, nợ P2 `ADDR-003-review`, điểm chặn release `ADDR-003`).
8. Tệp rác untracked `docs/ops/UI-52-deploy.md.n218-khong-dung` còn nguyên (người xoá tay; không `git add`).
9. `git switch -c … origin/tich-hop/gd3-2` đặt upstream của nhánh WP là nhánh tích hợp — **luôn** `git push origin feat/gd3-wp31-diem-thuong` (tên nhánh tường minh); `git push` trần sẽ nhắm `tich-hop/gd3-2`.

**Chờ người** (không chặn việc đang làm):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Xoá tệp rác `docs/ops/UI-52-deploy.md.n218-khong-dung` | **Xoá** | đã loại khỏi mọi commit | tự xoá |
| 2 | Câu cũ `N220` §5 #1/#2 (`e2e-playwright` `next/font`; `D-468`/Q21 snapshot số nhà) và `N217`/`N218` (PR nháp `tich-hop/gd3-2` → `main`, PII địa chỉ) | như `N220` | — | như `N220` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W31-0` → mở `W31-1`** (`code`, F0–F2b: đọc SRS `loy-001`, `arch` thiết kế liên module + `docrev` + `decider` G2 theo M2; P13 đã duyệt, ngưỡng P1 trống = luôn cần duyệt). Điều kiện vào: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-31` exit 0 ✓. Hàng 👤 `W20-0n` (sandbox GHN, R3-2) làm trước được, không chặn bộ chạy.

```text
Trạng thái phiên: XONG W31-0 → mở W31-1.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp31-diem-thuong`: cắt từ `origin/tich-hop/gd3-2` (`3da19e7`); commit đóng phiên + push — nguồn sự thật `git log -1`.
- `tich-hop/gd3-2` giữ `3da19e7`: `W31-0` **không** phải hàng `dong-wp` ⇒ **không** đẩy vào nhánh tích hợp (chỉ ở `W31-6`).
- **Không** mở PR, **không** merge `main`.

## Hàng rào agent

| Vai | Lượt gọi (phiên này) | Ghi chú |
|---|---|---|
| `ba` | 2 (1 + 1 làm lại) | 0 ghi ngoài vùng; `codegraph_explore` 2 lần |
| `docrev` | 1 (vòng 5 kiểm nhanh) | `graph:` có trong docreview; 0 ghi ngoài vùng |
| `decider` | 1 | ghi `decisions.md` + `hang-doi-xem-lai.md`; cảnh báo "thiếu JSON" là dương tính giả (§5.6) |
| ORCH | — | ghi biên bản đợt B, `nhap-bien-ban-gd3-b.md`, `07`, handover (vùng ORCH) |

Số lần chặn dừng: 0. Ngoài vùng lọt: 0. Hạn mức `/usage`: chưa đo.
