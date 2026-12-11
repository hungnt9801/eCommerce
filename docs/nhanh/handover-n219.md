# Handover N219 — WP-19 / hàng `W19-4` (chuỗi `gd3-2`) — F4 QA phủ đủ 17 BR + F5 REV `PASS`

> Phiên `N219` · chuỗi `gd3-2` · WP-19 · hàng `W19-4` (`loai=code`, vai qa · rev) · nhánh `feat/gd3-wp19-chuan-hoa-dia-chi`
> (nhánh tích hợp `tich-hop/gd3-2` = `1bd9596`) · ngày 12/12/2026.

## 1. Đã xong — việc + số đo

| Việc | Kết quả / số đo | Commit |
|---|---|---|
| Baseline mở phiên | build **0 error**, 8 warning · unit **2904/2904** · hook **49/49** · link PASS · `probe-cong-tai-lieu -CheDo Code -WP WP-19` exit 0 | — |
| F4 `qa` — bảng phủ | Mục "F4 — Bảng phủ BR" trong `docs/tests/ADDR-003-testplan.md`: mỗi `BR-01`…`BR-17` một dòng, tên test đã grep có thật. `BR-15` (TC-27) là BR duy nhất thiếu test ⇒ thêm 2 ca `TC27_BR015_*` ở `AddressModuleKienTrucTests.cs` | `0ed7aaf` |
| F4 `qa` — negative control | `F4-NC-1` (thêm `ProjectReference` tới `src/eCommerce.Domain` vào `Address.EntityFrameworkCore.csproj` ⇒ đỏ `Assert.Equal`, khôi phục ⇒ xanh) · `F4-NC-2` (chèn token `MessagingErrorCodes` vào `AddressErrorCodes.cs` ⇒ đỏ `Assert.True`, khôi phục ⇒ xanh); `git diff -- modules src apps packages shared` rỗng sau cả hai | `0ed7aaf` |
| Sửa vòng 2 của `qa` | lượt đầu gây warning mới `xUnit2029` (build 9 warning) ⇒ `qa` đổi assert; ORCH đo lại: **8 warning, 0 error** | `0ed7aaf` |
| G4 | `check-agent-artifact.ps1 -Kind testplan … -Srs addr-003-…md` exit 0 ("BR trong SRS=17 · chưa có trong testplan=0"). **Lưu ý:** checker chỉ khớp chuỗi `BR-xx` ở bất kỳ đâu, nên trước phiên này nó "đạt giả" (đoạn nợ N218 nhắc tên BR); bảng F4 mới là ánh xạ thật | — |
| F5 `rev` (3 lượt: Domain+EF+migration · Application+HTTP · test/FE + VERDICT) | `docs/reviews/ADDR-003-review.md` **`VERDICT: PASS`**, **P1 = 0**, **P2 = 4**, P3 = 14; `check-agent-artifact.ps1 -Kind review` exit 0 | (chưa commit lúc viết — xem §7) |
| Cổng G3 | `pwsh -File tools/kiem-tat-ca.ps1` **exit 0**, **15 bước**, trên worktree sạch tại `0ed7aaf` (nhánh `gate/wp19-n219`, đã dọn): unit **2906/2906** (tăng 2) · integration **356/356** (10 phút 59 giây) · FE bước 7 + `gen:api` không đổi `schema.d.ts` (90/90 path) · log `artifacts/agents/n219/kiem-tat-ca.log` | — |
| `D-438` (DB dev đã seed) | (1) đọc `kiem-db.ps1` trước exit 0, đặt `Dat-CoBuocDoiMatKhau -Bat $true` · (2) cổng exit 0 · (3) `kiem-db.ps1` sau cổng **exit 0**, 25/25 bất biến DAT, 0 HỎNG | — |
| Ngoài cổng | build `dotnet build eCommerce.slnx --no-incremental` 0 error, 8 warning (không mới) · hook 49/49 · `kiem-link-tai-lieu.ps1` PASS · `pnpm build` chưa đo (đỏ trên Windows, `D-335`, chờ CI Linux ở `W19-5`) | — |

### 1a. Phát hiện P2 của `rev` (chủ + hạn ghi trong `docs/reviews/ADDR-003-review.md`)

| # | Nội dung | Chủ | Hạn |
|---|---|---|---|
| 1 | `BR-02` ở sổ cái chỉ dựa vào một nơi gọi: cột `From*Code`/`To*Code` nullable, CHECK chỉ ép `SchemaVersion in (1,2)` khi có giá trị; chưa có CHECK "có mã ⇒ có phiên bản" (migration chưa merge nên sửa tại chỗ được) | be + qa | trước merge `main` |
| 2 | `BR-08` (sổ cái append-only) không có test quét chặn `UpdateAsync`/`DeleteAsync` trên repo ledger; `TC10_TC32` chỉ xét setter/method khai báo trực tiếp | qa (+ be) | trước merge `main` |
| 12 | Snapshot có số nhà nằm trong `MessagingIdempotencyRecords.Result` (`AddressNormalizationAppService.cs:84-98`), không có đường xoá — liên quan `D-468` (DEC tạm chốt, đã chấp nhận ở WP-19) và Q21/R3-5 | người quyết; be thi công nếu sửa | trước release có dữ liệu khách thật |
| 13 | Job soát lại quét lại mọi lô `Applied` mỗi giờ, không có mốc "đã soát" | be | trước bật multi-tenant thật hoặc hàng đợi review > ~1 000 dòng |

## 2. Chưa xong / cắt giữa

Hàng `W19-4` đạt DoD (G3, G4, G5). Còn lại của WP-19: hàng `W19-5` (F6 `ops` + G6 `-DayDu` + FF vào `tich-hop/gd3-2` + `07` §13). Không tệp dở, không stash.

## 3. Migration đã áp

Không có (không đổi schema).

## 4. Quyết định mới

Không có `D-xx` mới trong phiên (0 tạm chốt DEC, 0 người chốt). `decider` không được gọi.

## 5. Nợ / rủi ro

1. **Vòng QA đã chạm trần 2 vòng/vai**: `P2 #2` (test quét ledger) và `P3 #18` (bảng F4 ghi "17/17 BR có test" hơi phóng đại: dòng `BR-08` chưa phủ đường repo; dòng `BR-13` dẫn `TC22` thay vì `D471_D475_BR013_*` ở `AddressReviewTests.cs:131`) **chưa được sửa** — chủ `qa`, hạn trước merge `main`; không gọi vòng 3 trong phiên này.
2. Test cũ của `BR-01/02/03/05/06/08/09/12/13/14/16/17` chưa có dòng negative control riêng ở tệp testplan (`qa` đã ghi rõ trong tệp, không khẳng định thêm).
3. Chưa chạy probe HTTP / Playwright cho `ADDR-003` (ngoài phạm vi hàng).
4. `rev` chưa đọc dòng nào của `AddressCandidateJson.cs` (30 dòng, chỉ kiểm qua nơi gọi); không chạy lại test (ORCH đã đo lại ở §1).
5. Còn nguyên nợ `N218` §5 (visual `#12` GUID, `#9/#18/#17`, `#23` lùi, e2 `#19` ngày thật thứ hai chờ G6 của `W19-5`, `kiem-openapi-drift` không chạy trên máy này, `pnpm build` Windows, CI `tich-hop/gd3-2` còn đỏ bước 27 tới `W19-5`, job `cong-tai-lieu` run `48803445437` chưa xem nguyên nhân).
6. Tệp rác untracked `docs/ops/UI-52-deploy.md.n218-khong-dung` còn nguyên (người xoá tay; không `git add`).
7. Cảnh báo hàng rào "thiếu khối JSON cuối" ở `qa` (`a65f86c1…`) là cảnh báo đã biết — báo cáo có khối JSON.

**Chờ người** (không chặn việc đang làm):

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | `P2 #12`: xác nhận `D-468` (lưu snapshot có số nhà trong bảng idempotency) tới khi chốt Q21/R3-5, hay bắt buộc chỉ lưu kết quả tối giản trước release? | **Xác nhận `D-468` tới khi chốt Q21; ghi chặn release** (rẻ lùi: đổi một chỗ ở `AddressNormalizationAppService`) | review vẫn PASS, ghi nợ có hạn | dán sau `/chay-phien-code chuoi=gd3-2` |
| 2 | Xoá tệp rác `docs/ops/UI-52-deploy.md.n218-khong-dung`? | **Xoá** | đã loại khỏi mọi commit | tự xoá |
| 3 | Xem `D-486`/`D-487`/`D-488` và các câu cũ của `N217` (PR nháp `tich-hop/gd3-2`, `upload-artifact` visual, PII địa chỉ) | như `N218` | — | như `N218` |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG WP-19 → mở lại WP-19.** Hàng kế: `W19-5` (F6 `ops` + G6 `kiem-tat-ca.ps1 -DayDu`, FF `tich-hop/gd3-2`). Lưu ý G6 trên Windows đỏ tất yếu ở so ảnh — lấy G6 bằng dispatch `ci.yml` trên nhánh WP (Linux).

```text
Trạng thái phiên: DỞ DANG WP-19 → mở lại WP-19.
/chay-phien-code chuoi=gd3-2
```

## 7. Trạng thái nhánh

- `feat/gd3-wp19-chuan-hoa-dia-chi`: `0ed7aaf` đã push; commit đóng phiên (review + handover + bảng + `07` §13) sau đó — nguồn sự thật `git log -1`.
- `tich-hop/gd3-2`: không đổi (`1bd9596`).
- **Không** mở PR, **không** merge `main`.

**Hàng rào agent**

| Vai | Lượt gọi (kể cả gọi tiếp) | Ghi chú |
|---|---:|---|
| `qa` | 2 | lượt 1 làm F4; lượt 2 sửa warning `xUnit2029` (chạm trần 2 vòng) |
| `rev` | 3 | chia lượt theo vùng (Domain+EF · Application+HTTP · FE+test+VERDICT); ghi báo cáo từ lượt 1 nên không mất kết quả |
| `decider` | 0 | — |
| Cảnh báo ngoài vùng | 0 | `qa` chỉ ghi `AddressModuleKienTrucTests.cs` + testplan; `rev` chỉ ghi `ADDR-003-review.md` |
