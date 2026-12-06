# Handover N171 — WP-50 · `U50-1` (U1 thiết kế POS)

- **Chuỗi:** `ui-1` · **WP:** WP-50 · **Hàng:** `U50-1` (loai `ui`, bước `U1 thiết kế`) · **Nhánh:** `feat/ui-wp50-pos`
- **Nền:** `tich-hop/ui` = `7bc0182` (sau WP-49) · **Phiên:** N171 · **Ngày:** 03/12/2026

## 1. Đã xong

| Việc | Vai | Kết quả + số đo |
|---|---|---|
| Đặc tả POS | `ux` | `docs/ui/10-pos.md` **mới**, 883 dòng, đủ §1–§8, **24 BR** (`BR-01`…`BR-24`) phủ: phím F1/F3/F4/F6/F8/F9/F10, quét 3 chế độ, đa tab IndexedDB (F5 không mất), mở tab p95 < 100 ms, toàn màn hình, thanh toán nợ, CK 1-trong-2, outbox idempotent, vá A-02/A-03/A-05/A-07/A-12/A-15, i18n `common.pos.*`, danh sách ảnh 12/13/14 + 4 story `Templates/POS` |
| Kiến trúc tách `PosTerminal` | `arch` | `docs/ui/01-kien-truc-ui.md` **§17 mới**, +279 dòng: đúng **7 tệp** `components/pos/terminal/*` + hook `usePosTabs`, sở hữu state/IndexedDB một cửa, một effect `keydown`, props khép kín, rủi ro **R38–R45**, lệch phát hiện §17.7, điều kiện xanh §17.8 |
| Kiểm tài liệu | `docrev` | `docs/reviews/UI-50-docreview.md`: vòng 1 **DOC-CHANGES 0 P1/11 P2/14 P3** → vòng 2 **0 P1/3 P2/4 P3** → xác nhận sửa cuối **DOC-OK 0 P1/0 P2/0 P3** |
| Chốt câu mở | `decider` | **`D-387`…`D-391`** (TẠM CHỐT DEC): quét 3 chế độ; giữ shell/lấp đầy `main`; `Tabs` 38 comfortable; 2 prop additive `EditableGrid`; `Ctrl+Enter`=Lưu / `Ctrl+Shift+Enter`=Lưu+in |
| Bảng phiên | ORCH | Hàng `U50-3` bổ sung vai **`ds · fe`** (docrev P2 #9); registry `agents/state/phien-ui-1.json` đồng bộ, `PH check` OK |

**Cổng máy (ORCH tự chạy, không tin số vai báo):**

| Lệnh | Exit | Số đo |
|---|---|---|
| Baseline `kiem-link-tai-lieu.ps1` | 0 | PASS — 458 tệp md · 1 369 link · 2 906 backtick · 0 chết |
| Baseline `check:mermaid` | 0 | 214 khối · 0 lỗi |
| Baseline `hooks.test.mjs` | 0 | **49/49** pass |
| `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-50` | 0 | **XANH** (WP-50 không có mã tài liệu) |
| `check-agent-artifact.ps1 -Kind docreview` | 0 | **DAT** — verdict `DOC-OK` · P1=0 · P2=0 |
| `check-agent-artifact.ps1 -Kind decision -Id D-387…D-391` | 0 ×5 | **DAT** cả 5 |
| Đóng: `kiem-link-tai-lieu.ps1` | 0 | PASS — 460 tệp md · 1 391 link · 2 931 backtick · 0 chết |
| Đóng: `check:mermaid` | 0 | 214 khối · 0 lỗi |
| Đóng: `hooks.test.mjs` | 0 | **49/49** pass |
| `git diff -- '*.cs' '*.ts' '*.tsx' '*.sql'` | — | **rỗng — 0 tệp code** |

**Tệp đổi:** `docs/ui/10-pos.md` (mới) · `docs/reviews/UI-50-docreview.md` (mới) · `docs/ui/01-kien-truc-ui.md` (+279) ·
`docs/nhanh/decisions.md` (+5) · `docs/agents/hang-doi-xem-lai.md` (+5) · `docs/agents/bang-phien-ui-1.md` (2/2) ·
`agents/state/phien-ui-1.json` (8/6). **0 `.cs`, 0 migration, 0 lockfile/gói/env.**

## 2. Chưa xong / cắt giữa

**Không cắt giữa.** `U50-1` đạt DoD `ui-pipeline` §1: DOCREV `DOC-OK` · `check-agent-artifact -Kind docreview` exit 0 ·
`-Kind decision` exit 0 · `kiem-link` PASS · 0 tệp code. Các hàng `U50-2`…`U50-5` là việc **kế tiếp của WP-50**, không phải việc dở.

## 3. Migration đã áp

**Không có** — 0 `.cs`, không chạm DB, không cần `pg_dump`.

## 4. Quyết định mới

- **`D-387`** (Q1) — nhận tạm 3 chế độ quét `scan`/`search`/`quantity`; `04` §6.3 chỉ ghi "3 chế độ như Nhanh", `evidence/` không có số đo POS ⇒ định nghĩa tạm, dựng+test ở `U50-3`; nợ khảo sát Nhanh.
- **`D-388`** (Q2) — **giữ shell `WP-47`, POS lấp đầy `main`** (`calc(100dvh - 52px - 2*var(--space-5))`, giỏ `overflow:auto` + `min-height:0`); bỏ shell cần WP riêng + `D-xx` người.
- **`D-389`** (Q3) — `Tabs` **38 comfortable / 34 compact** theo `D-354`; route POS = 38; ảnh `12-pos-bill` rebaseline **đúng 1 lần** ở `U50-3`; không override 34.
- **`D-390`** (Q4) — đúng **2 prop additive** `EditableGrid` (`rowProps`, `showRowNumber`), chữ ký `& Record<string, string|number|undefined>`, `rowNumber` 1-based, gắn mọi `<tr>` dữ liệu, không `tfoot`, default `showRowNumber=true`; **không** thêm `max`/`emptyMessage` (giỏ rỗng do app render cạnh grid).
- **`D-391`** (Q5) — `Ctrl+Enter` = Lưu (F9), `Ctrl+Shift+Enter` = Lưu+in (F10), guard `ctrlKey && !altKey && !metaKey`, giữ single-flight `saving`.
- **Q6** (QR bản in) — không cần `D-xx` mới: đã ngoài phạm vi theo `D-376`; giữ route in `WP-49`.

Cả 5 dòng ở trạng thái **TẠM CHỐT (DEC, uỷ quyền `D-327` ⑥ / hồ sơ §2.1 M2)**, `reverseCost = THAP`, `reviewBefore = U50-3 + release`;
đã thêm dòng vào `docs/agents/hang-doi-xem-lai.md`; `check-agent-artifact -Kind decision` **DAT** cả 5.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | Tên/ngữ nghĩa 3 chế độ quét của Nhanh **chưa đo** (`D-387`) | `ux`/khảo sát | Định nghĩa tạm đủ dựng; nếu cần khớp tuyệt đối ⇒ khảo sát trước `U50-3` |
| 2 | Số đo POS của Nhanh chưa có: rail 340 px, chữ giỏ 13 px, dòng giỏ 48/40 (đề xuất — chưa đo) | `docrev`/`ux` | Tab 38 đã có căn cứ `D-354`; các số còn lại ghi "đề xuất" |
| 3 | `paymentLabel` còn trong `lib/pos.ts` cho route in `print/bill/[id]` (WP-49) | `fe` WP-49 sau | POS map `common.pos.payment.*` tại khối; `paymentKey` chỉ additive |
| 4 | 2 prop additive `EditableGrid` chưa dựng | `ds` (`U50-3`) | `D-390`; mặc định y hệt ⇒ 0 ảnh story cũ đổi |
| 5 | `D-334` checker testplan không đọc `## §1.` · `D-335` `pnpm build` EPERM Windows | người / CI | Kế thừa N170 |
| 6 | `D-384` ngoại lệ 6 tệp **không lập tiền lệ**; WP-50 không xin ngoại lệ tệp | người | Chỉ học recipe mask `D-385`/`D-386` |
| 7 | 5 `D-387`…`D-391` chờ người duyệt lô | người | Đã vào hàng đợi xem lại |

**Chờ người** (gom một lần; kế thừa N167–N170):
| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt `D-365`…`D-391` trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 2 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 3 | `pnpm build` EPERM Windows (`D-335`) | **Chấp nhận, chờ CI Linux** | Không lách cấu hình | Dán ở phiên kế |
| 4 | Sửa checker `D-334` (regex `## §1.`) | **Sửa sớm để cổng testplan tự động** | ORCH kiểm tay | Dán ở phiên kế |
| 5 | Định dạng tiền `vi`: giữ dấu chấm (`D-347`) | **Giữ dấu chấm** | Không đổi | Dán ở phiên kế |
| 6 | Tên 3 chế độ quét Nhanh (`D-387`) | **Dùng tạm `scan`/`search`/`quantity`** | Dựng+test ở `U50-3` | Dán ở phiên kế nếu muốn đổi |
| 7 | Số đo POS Nhanh (rail/chữ/dòng) | **Dùng đề xuất, đo lại khi có ảnh Nhanh** | Ghi "chưa đo" | Dán ở phiên kế nếu có dữ liệu |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U50-1` → chuyển sang `U50-2` (WP-50).**

- `U50-2` (loai `ui`, bước `U2 dựng`, vai `fe`): tách `PosTerminal` theo `01` §17 và `10-pos` §8.1 — **đúng 7 tệp** `components/pos/terminal/*` + hook `usePosTabs`; `PosTerminal.tsx` ≤ 120 dòng; **0 pixel / 0 hành vi**, giữ `data-pos-*`, `div.nh-card`, URL/query, IndexedDB, API; ảnh `12/13/14` **0 px**; `pnpm test` không giảm.
- Điều kiện vào: probe `-CheDo Code -WP WP-50` XANH (đã XANH); đọc `10-pos.md` §1.2/§3/§4.1/§8.1 + `01` §17.
- Không làm phần `U50-3` (Templates/POS, `Tabs` 38, i18n, `EditableGrid` props) trong `U50-2`.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp50-pos` — cắt từ `origin/tich-hop/ui` = **`7bc0182`** (đỉnh WP-49); commit đóng phiên (handover + `07` + registry + `10-pos.md` + docreview + `D-387`…`D-391`) là commit **kế tiếp**.
- **Chưa push** trước commit đóng; sau commit sẽ push `origin/feat/ui-wp50-pos`.
- **Không** merge `main`, **không** mở PR (PR xếp chồng mở cuối chuỗi).
- Diff phiên: **7 tệp** (2 tệp mới, 5 tệp sửa); **0 `.cs`**, 0 migration, 0 lockfile/gói.

---

**Hàng rào agent** (phiên `N171`): `ux` **4 lượt** (1 lượt chạm trần 40 turn — chưa ghi tệp, ORCH nhắc ghi; 1 lượt sửa vòng 2 + 2 lượt vá) ·
`arch` **3 lượt** · `docrev` **3 lượt** (1 lượt chạm trần 60 turn — chưa ghi tệp, ORCH nhắc ghi; 2 lượt kiểm) · `decider` **1 lượt**.
**0** ghi ngoài vùng, **0** sửa tệp code/test, **0** đổi `schema.d.ts`/lockfile; ORCH đo lại toàn bộ cổng.
