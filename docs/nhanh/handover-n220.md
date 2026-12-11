# Handover N220 — WP-19 / hàng `W19-5` (chuỗi `gd3-2`) — F6 `ops` + G6 xanh trên CI Linux, đóng WP-19

> Phiên `N220` · chuỗi `gd3-2` · WP-19 · hàng `W19-5` (`loai=dong-wp`, vai ops · ORCH) · nhánh `feat/gd3-wp19-chuan-hoa-dia-chi`
> (nhánh tích hợp `tich-hop/gd3-2` = `1bd9596` trước phiên) · ngày 12/12/2026.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Commit |
|---|---|---|
| Baseline mở phiên | build `dotnet build eCommerce.slnx --no-incremental` **0 error, 8 warning** (không mới) · unit **2906/2906** · hook **49/49** · `kiem-link-tai-lieu.ps1` PASS (0 tham chiếu chết) · `probe-cong-tai-lieu -CheDo Code -WP WP-19` exit 0 | — |
| F6 `ops` | `docs/ops/ADDR-003-deploy.md` (6 mục theo khuôn `ADDR-002`): phạm vi, cấu hình (khoá `Address:Normalization:JobPeriodMinutes` + 3 ABP Setting `Address.Normalization.{RenormalizeJob,BatchJob,ReviewExpiry}.Enabled`), thứ tự triển khai + SQL kiểm `NULLS NOT DISTINCT`, đường lùi (không `Down`/`DROP`), 3 điểm chặn release, nợ P2. Dump DB dev `artifacts/pg-dump/N214-W19-2.dump` **4.006.581 byte** (khớp handover N214). Link PASS, mermaid 215 khối / 0 lỗi | `7007eb3` (+ commit đóng phiên) |
| **G6** (`D-447`) | `gh workflow run ci.yml --ref feat/gd3-wp19-chuan-hoa-dia-chi -f lyDo=…` — **một** lượt, run **`48878064178`**, head `7007eb3`, attempt 1, `ubuntu-latest`: job **`cong-15-buoc` success** · `Evidence.json` `verdict = Passed`, `runAttempt = 1`, **27/27** bước (tối thiểu 12), 0 bước bỏ qua · unit 2906/2906 · integration 356/356 · E2E 167/167 · so ảnh **27/27** khớp + 27 axe (92 passed) · bundle `< 200 KB` + perf `tatCaDat=True` đạt · job `openapi-drift` **success**. Bằng chứng: `artifacts/agents/n220-ci/` | — |
| Job `e2e-playwright` | **đỏ** ở bước setup 7 "Build Web Admin": `next build` lỗi `next/font` (`TypeError: Cannot read properties of null (reading '1')`, tải Google Font Inter) — chưa chạy ca nào. Ngoài 27 bước `-DayDu`; `apps/admin-web/app/layout.tsx` không đổi trong WP-19; E2E cùng attempt trong `cong-15-buoc` xanh (8/8 luồng + 167/167). Xử lý theo tiền lệ `D-421` ①(b) (setup hạ tầng, không rerun — `D-418`) ⇒ **nợ có chủ** (§5) | — |
| `07` §13 | một dòng `W19-5 (N220)` | commit đóng phiên |

**Điều kiện `D-447` ①(5):** commit sau `headSha 7007eb3` chỉ được chạm `docs/**`, `agents/state/**`, `artifacts/agents/**` — kiểm `git diff --name-only 7007eb3..HEAD` trước FF (kết quả ở §7).

## 2. Chưa xong / cắt giữa

Không. `W19-5` đạt DoD; WP-19 đóng. Không tệp dở, không stash.

## 3. Migration đã áp

Không có (phiên này không đổi schema; migration `Add_Addr003_ChuanHoaDiaChi` đã áp ở N214 sau `pg_dump`).

## 4. Quyết định mới

Không có `D-xx` mới (`decider` không được gọi).

## 5. Nợ / rủi ro

1. **`e2e-playwright` đỏ ở setup `next build` / `next/font` (tải Google Font)** — chủ `ops`, hạn trước PR `tich-hop/gd3-2` → `main`. Chưa biết là chập chờn mạng runner hay do cấu hình: `cong-15-buoc` cùng head build Web Admin xanh. Không rerun cùng head (`D-418`); xem lần chạy kế (PR nháp) — nếu lặp lại ⇒ tự host font (bỏ `next/font/google`) là một WP hạ tầng nhỏ.
2. Nợ P2 của `docs/reviews/ADDR-003-review.md` (chủ + hạn trong tệp đó): `#1` CHECK "có mã ⇒ có phiên bản" ở sổ cái (sửa migration tại chỗ ⇒ dựng lại DB dev, CHECK Ledger 7 → 9), `#2` test quét ledger `BR-08`, `#12` snapshot số nhà trong `MessagingIdempotencyRecords.Result` (`D-468`/Q21), `#13` job soát lại quét mỗi giờ không có mốc. `P3 #18` (bảng F4 `BR-08`, `BR-13`) chưa sửa — chủ `qa`.
3. **Điểm chặn release** (`docs/ops/ADDR-003-deploy.md` §1.1): PII `freeText` (`D-454`, R3-5, Q21) · `D-468` · nguồn ĐVHC production dùng giả lập (`D-93`, R3-7). Merge `main` còn cần biên bản **người** ký.
4. Còn nguyên nợ `N218`/`N219` §5: visual `#12` GUID, `#9/#18/#17`, `#23` lùi; probe HTTP / Playwright riêng cho `ADDR-003` chưa có; `pnpm build` trên Windows đỏ (`D-335`) nhưng **Linux xanh** trong `cong-15-buoc` này; `rev` chưa đọc `AddressCandidateJson.cs`.
5. `Evidence.json` / `gate.log` chỉ nằm ở `artifacts/agents/n220-ci/` (gitignored) — `ops` ghi tóm tắt vào `ADDR-003-deploy.md` §5.
6. Tệp rác untracked `docs/ops/UI-52-deploy.md.n218-khong-dung` còn nguyên (người xoá tay; không `git add`).
7. Cảnh báo hàng rào "thiếu khối JSON cuối" ở `ops` (`a0d23405…`, lần 1) là cảnh báo đã biết — báo cáo có khối JSON.

**Chờ người** (không chặn việc đang làm):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | `e2e-playwright` đỏ ở setup `next/font` — mở WP hạ tầng tự host font ngay, hay đợi lần CI kế (PR nháp) xem có lặp? | **Đợi lần CI kế; lặp lại thì tự host font** (rẻ lùi) | không rerun; ghi nợ có chủ | dán sau `/chay-phien-code chuoi=gd3-2` |
| 2 | `P2 #12`/`D-468` — xác nhận giữ snapshot có số nhà trong bảng idempotency tới khi chốt Q21 (như `N219`) | **Xác nhận `D-468`; ghi chặn release** | WP-19 đã FF với nợ có hạn | như `N219` |
| 3 | Xoá tệp rác `docs/ops/UI-52-deploy.md.n218-khong-dung` | **Xoá** | đã loại khỏi mọi commit | tự xoá |
| 4 | Câu cũ `N217`/`N218` (PR nháp `tich-hop/gd3-2` → `main`, `D-486`…`D-488`, PII địa chỉ) | như `N218` | — | như `N218` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG WP-19 → mở WP-31.** Hàng kế theo `PH next`: `W31-0` (cổng tài liệu `07` WP-31: BA sửa P1 chéo POS + 2 P2). Hàng 👤 `W20-0n` (sandbox GHN, R3-2) và `W31-0n` (P13) làm trước được, không chặn bộ chạy; WP-20 sau đó.

```text
Trạng thái phiên: XONG WP-19 → mở WP-31.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp19-chuan-hoa-dia-chi`: `7007eb3` đã push (đúng head của run G6); commit đóng phiên sau đó chỉ chạm `docs/**`, `agents/state/**` — nguồn sự thật `git log -1`.
- `tich-hop/gd3-2`: `1bd9596` → fast-forward tới đỉnh nhánh WP-19 (SHA ghi ở câu trả lời cuối; bị từ chối ⇒ không force, `PH dodang`).
- **Không** mở PR, **không** merge `main`.

**Hàng rào agent**

| Vai | Lượt gọi | Ghi chú |
|---|---:|---|
| `ops` | 2 | lượt 1 viết `ADDR-003-deploy.md`; lượt 2 (tiếp) điền dòng G6 — hook chặn ORCH sửa `docs/ops/**` nên giao lại cho `ops` |
| `decider` | 0 | — |
| Cảnh báo ngoài vùng | 0 | `ops` chỉ ghi `docs/ops/ADDR-003-deploy.md` |
