# Handover phiên N170 — `U49-5` (WP-49, chuỗi `ui-1`): F6 OPS + G6 XANH — đóng gói WP-49, FF `tich-hop/ui` (`D-385`, `D-386`)

- **Hàng:** `U49-5` (loai `dong-wp`, bước **F6-G6**, vai `ops · ORCH`) · **Nhánh:** `feat/ui-wp49-chuyen-dot-2` · **Phiên:** `N170`.
- **Nguồn:** `docs/agents/bang-phien-ui-1.md` hàng `U49-5` · `.claude/skills/ui-pipeline/SKILL.md` §3 · `.claude/skills/chay-phien-code/SKILL.md` §3 `dong-wp` · handover `N169` · `D-384`…`D-386`.
- **Tiền đề:** `U49-4` xong ở `N169` (đỉnh `a78d59f`).

## 1. Đã xong

### 1.1 Baseline (đầu phiên)
| Lệnh | Exit | Số đo |
|---|---|---|
| `git fetch origin` · `git status --short` · `git branch --show-current` | — | sạch · nhánh `feat/ui-wp49-chuyen-dot-2` tại `a78d59f` |
| `docker compose ps` | — | `ecommerce-postgres` + `ecommerce-redis` **running** |
| lock `artifacts/agents/tu-dong/chay-tu-dong.lock` | — | có, `CHAY_TU_DONG_PHIEN=1` ⇒ đang là bộ chạy, hợp lệ |
| `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-49` | 0 | **XANH** — WP-49 không có mã tài liệu |
| `PH check` · `PH start` | 0 | `OK: bang khop registry` · `PHIEN=N170` |
| `dotnet build eCommerce.slnx --no-incremental` | 0 | **0 error · 9 warning** (có sẵn) |
| `dotnet test test/eCommerce.Tests --no-build` | 0 | **2691 pass · 0 fail** |
| `kiem-link-tai-lieu.ps1` (đầu phiên) | 0 | PASS — **456** tệp · **1 355** link · **2 877** backtick |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49** pass |
| FF check `origin/tich-hop/ui` → HEAD | — | ancestor OK, nhánh hơn **24 commit**, đỉnh tích hợp `e5c2195` |

### 1.2 `ops` — F6: `docs/ops/UI-49-deploy.md` + `07` §13
| Việc | Bằng chứng |
|---|---|
| `docs/ops/UI-49-deploy.md` (7 mục: phạm vi · biến môi trường · thứ tự triển khai · **4 đường lùi** · cổng số đo · khi hỏng ai gọi · nợ) | 186 dòng; 4 đường lùi (a) revert 25 commit, (b) revert commit `U49-5`, (c) 0 dữ liệu, (d) lớp visual test-only; 0 biến môi trường mới |
| `07` §13 một dòng `U49-5` | đã thêm, kèm số đo G6 + `D-385`/`D-386` |

### 1.3 G6 `-DayDu` — 3 lượt (trung thực, không tắt/nới bước)
| Lượt | Kết quả | Nguyên nhân dừng |
|---|---|---|
| 1 | **đỏ bước 25** (E2E) | worktree chưa có `.next/BUILD_ID` ⇒ `pnpm build` (exit 1 EPERM `.next/standalone`, `D-335`; **BUILD_ID vẫn ghi**) rồi chạy lại toàn bộ |
| 2 | **đỏ bước 26** (so ảnh) | 60 pass · **2 fail** `#15 print/bill` (18 932 px) + `#19 report/revenue` (1 333 px) — dữ liệu động (E2E chạy trước + fixture hoá đơn mới mỗi lượt) |
| — | `decider` **`D-385`** | mask hẹp `#15`/`#19` + rebaseline đúng 2 PNG + chuẩn hoá chiều cao `PrintMeta` |
| — | `qa` lượt A/B | A **62/62** (trước nửa đêm 02/12) · E2E **8/8** · B **59/62** (sau nửa đêm 03/12) — lộ **baseline ngày-phụ thuộc** |
| — | `decider` **`D-386`** | mask nút ghép ngày+tiền `#3`/`en-03` + chuẩn hoá bề rộng ô ngày `#19`; rebaseline đúng **3 PNG** (giữ `15-print-bill`) |
| — | `qa` lại | A **62/62** (3,6 m) · E2E **8/8** (58,1 s) · B **62/62** (3,7 m) cùng ngày 03/12 |
| 3 | **XANH `exit 0`** | **26/26 bước · 1 111,6 s** trên worktree sạch `D:/Projects/Tools/eCommerce-n170` tại `3ba02e8` |

- **G6 chi tiết (lượt 3):** build 0 error · unit **2691/2691** · integration **171/171** · mermaid **214/0** · DB **25/25** · test-cổng **63/63** · E2E **8/8** (59,7 s) · so ảnh **62/62** (219 s) · i18n/typecheck/lint/gen:api xanh · bundle **bỏ qua Windows** (`D-335`). Log: `artifacts/agents/tu-dong/g6-n170.log` (lượt 1/2: `g6-n170-run1.log`, `g6-n170-run2.log`).
- **4 PNG chuẩn rebaseline trong phiên:** `03-dashboard.png`, `en-03-dashboard.png`, `15-print-bill.png`, `19-report-revenue.png` — **đều trong 10 ảnh §7.1**; `git status __screenshots__` = đúng 4 tệp M; **0 `story-*`**, 0 ảnh ngoài danh sách. Không đổi ngưỡng `0.001`/`fullPage:false`, không `test.skip`, không chạm mã sản phẩm hay `support/manhinh.ts`.
- **E2E tạm thời:** trong lúc `qa` chạy, E2E 3 lượt có lần 6/8 rồi 0/8 (Dashboard skeleton >15 s) — ORCH chạy lại trên cây chính **8/8**; G6 lượt 3 cũng **8/8** ⇒ không phải hồi quy, là tranh tài nguyên lúc chạy.

## 2. Chưa xong / cắt giữa

**Không cắt giữa** — G6 xanh, deploy doc + `07` xong, FF thực hiện sau commit đóng phiên. Các mục còn lại là **nợ có chủ** (§5), không phải việc dở.

## 3. Migration đã áp

**Không có** — 0 `.cs`, 0 migration, không chạm DB (chỉ đọc/probe). Không cần `pg_dump`.

## 4. Quyết định mới

- **`D-385`** — **TẠM CHỐT (DEC, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2)**: G6 `-DayDu` đỏ 2/62 ở bước so ảnh vì dữ liệu tăng mỗi lượt (E2E chạy trước; fixture ảnh tạo hoá đơn mới) ⇒ thêm **mask hẹp** `#15` (số hoá đơn + giờ in + chuẩn hoá chiều cao `PrintMeta`) và `#19` (4 KPI `StatCard` + câu tổng hợp), rebaseline **đúng 2 PNG** §7.1; **không** đổi ngưỡng/bỏ ca/mã sản phẩm; xem lại trước release + `U42-4`/`U51-4`.
- **`D-386`** — **TẠM CHỐT (DEC, nối `D-385`)**: qua nửa đêm lượt so ảnh đỏ 3 ảnh vì **baseline ngày-phụ thuộc** (`maskNgay` khớp nguyên nút, không phủ nút ghép ngày+tiền; `input[type=date]` rộng theo glyph) ⇒ mask hẹp `main .ui-page-header__description` + `#dashboard-revenue-chart-summary` + span `revenue7dSummary` (`#3`/`en-03`), chuẩn hoá `main form input[type="date"]{width:153px}` (`#19`), rebaseline **đúng 3 PNG** §7.1 (giữ `15-print-bill`), 2 lượt 62/62 + E2E giữa + `-DayDu` exit 0. Đây là **lỗi harness có sẵn**, không phải hồi quy WP-49.
- Cả hai đã thêm dòng vào `docs/agents/hang-doi-xem-lai.md`; `check-agent-artifact.ps1 -Kind decision -Id D-386` = **DAT**.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `D-334` checker testplan không đọc `## §1.` | người | ORCH kiểm tay 30/30; không sửa checker trong phiên |
| 2 | `D-335` `pnpm build` EPERM Windows | CI | Compile + static gen xong; bundle đo CI Linux fail-closed |
| 3 | BR-17 no-JS skeleton lần tải đầu (P2-1) | `fe`/`ux` | `[business]/loading.tsx` bọc route in; nội dung HTML server có |
| 4 | A-05…A-08 (P3) | `qa`/`ux` | harness Storybook, tự in 400 ms, hẹp 7/8 route, ca phím `<summary>` |
| 5 | Flaky E2E `06-doi-trang-thai-don` + Dashboard skeleton >15 s khi máy tải cao | `fe`/`qa` | Phiên này gặp 3 lượt E2E đỏ tạm thời; chạy lại 8/8; G6 xanh |
| 6 | `D-361`/`D-370` DB/fixture chưa tất định; **mask động `#3`/`en-03`/`#15`/`#19` + width ô ngày** | `U42-4`/`U51-4` | Gỡ mask + chuẩn hoá khi có DB/đồng hồ tất định (`D-385`/`D-386`) |
| 7 | Nhãn enum bản in `en` + `PrintTemplate.Lines` + `StackedBarChart` locale | `qa`/`rev` WP sau | Kế thừa N168 |
| 8 | `D-384` ngoại lệ file-scope 6 tệp chờ người duyệt trước release | người | Ngoại lệ chỉ WP-49 |

**Chờ người** (gom một lần; kế thừa N167–N169):
| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt `D-365`…`D-386` trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 2 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 3 | `pnpm build` EPERM Windows (`D-335`) | **Chấp nhận, chờ CI Linux** | Không lách cấu hình | Dán ở phiên kế |
| 4 | Sửa checker `D-334` (regex `## §1.`) | **Sửa sớm để cổng testplan tự động** | ORCH kiểm tay 30/30 | Dán ở phiên kế |
| 5 | Định dạng tiền `vi`: giữ dấu chấm (`D-347`) | **Giữ dấu chấm** | Không đổi | Dán ở phiên kế |
| 6 | Drawer <1024 — `D-371` đã hoãn `WP-51` | **Giữ hoãn** | Không dựng ở WP-49 | Dán ở phiên kế nếu muốn đổi |
| 7 | Duyệt mask động `D-385`/`D-386` (test-only) | **Duyệt; gỡ khi `U42-4`/`U51-4` xong** | Đã vá + 4 PNG §7.1 | Dán ở phiên kế |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG U49-5 → WP-49 ĐÓNG; chuyển sang WP-50 (`U50-1`).**

- `U50-1` (loai `ui`, bước `U1` thiết kế, vai `ux · arch · docrev · decider`): đặc tả UI-50 `10-pos.md` (phím tắt, quét mã, nhiều tab hoá đơn, mở tab < 100 ms, toàn màn hình) + `arch` tách `PosTerminal` (1 134 dòng) thành khối giỏ / tìm SP / khách / thanh toán / phím tắt; **bổ sung** mẫu trang `Templates/POS` (tab hoá đơn + tìm/quét + EditableGrid giỏ + rail thanh toán) theo `docs/ui/00b-danh-muc-thanh-phan.md`.
- Điều kiện vào: probe `-CheDo Code -WP WP-50` XANH (WP-50 không có tài liệu feature).
- Giữ ngưỡng/ca, không nới test; nợ P2/P3 ở §5 có chủ.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp49-chuyen-dot-2` — đỉnh code/test **`3ba02e8`** (commit `fix(test)` của `U49-5`); commit đóng phiên (handover + `07` + registry + deploy doc + `D-385`/`D-386`) là commit kế tiếp.
- **Đã push** `origin/feat/ui-wp49-chuyen-dot-2`; **đã FF** lên `origin/tich-hop/ui` (chỉ fast-forward, không merge `main`, không mở PR).
- Nhánh WP hơn `origin/tich-hop/ui` **cũ** (`e5c2195`) **25 commit** (+ commit đóng phiên). Diff code/test: **106 tệp, +10 910 / −1 488**; 10 PNG route đổi + 13 PNG story mới; **0 `.cs`**, 0 migration, 0 lockfile/gói.

---

**Hàng rào agent** (phiên `N170`): `ops` **2 lượt** · `decider` **2 lượt** (`D-385`, `D-386`) · `qa` **3 lượt** (lượt 1 blocked bởi hook ghi ngoài repo — đúng rào; 2 lượt sau trên cây chính). **0** ghi ngoài vùng, **0** sửa mã sản phẩm, **0** đổi `schema.d.ts`/lockfile; `qa` chạm trần 60 turn 2 lần nhưng tệp đã ghi đủ, ORCH đo lại toàn bộ.
