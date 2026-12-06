# Handover N176 — WP-51 · `U51-1` (U1 thiết kế: README nền tảng UI + §18 quản trị + đề xuất sửa `04`)

- **Chuỗi:** `ui-1` · **WP:** WP-51 · **Hàng:** `U51-1` (loai `ui`, bước `U1 thiết kế`, vai `ux · arch · docrev`) · **Nhánh:** `feat/ui-wp51-quan-tri`
- **Nền:** `origin/tich-hop/ui` = `2bc865b` · **Phiên:** N176 · **Ngày:** 03/12/2026 · **Điều kiện vào:** `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-51` **XANH** (07 ghi WP-51 "Không có tài liệu feature")

## 1. Đã xong

| Việc | Vai | Kết quả + số đo |
|---|---|---|
| Tài liệu đóng góp `docs/ui/README.md` (mới) | `ux` | **343 dòng**, 5 phần: bản đồ `docs/ui/*` · cách dùng (import một cửa, token, theme/mật độ, i18n, định dạng VN, 3 trạng thái, chống bấm lặp) · thêm component (cây T1/T2/T3, story sáng/tối/compact, Vitest + axe, khoá i18n, chính sách gói) · checklist **R-01…R-21** · trạng thái & việc kế tiếp |
| Cập nhật kiến trúc `docs/ui/01-kien-truc-ui.md` theo thực tế | `arch` | Thêm **§18** (dòng 1752–~1930): 18.1 đầu vào đo được + phân vai · 18.2 luật ESLint L1–L6 + thứ tự warn→sửa→error · 18.3 gỡ `.nh-*` + hình học · 18.4 audit 27 route thật · 18.5 bản vá CI · 18.6 R46–R52 · 18.7 điều kiện xanh · 18.8 câu mở. Sửa 7 mục cũ lỗi thời (đầu tệp, §2, §4.2, §5.3, §7.3, §9.2, §10.1/§10.2). Diff **+313 / −47** |
| Đề xuất sửa `04` §1 cho NGƯỜI | `arch` | `docs/inbox/UI-51-de-xuat-04.md` (mới, **62 dòng**): 12 dòng chênh lệch đã đo (`react-query`/`nuqs`/`Recharts`/`Tiptap`/`dayjs`/`shadcn` không có; TanStack Table 9.x; `next-auth 5.0.0-beta.32`; `next 15.5.28`/`react 19.3.1`; E2E 8 luồng). `arch` **không** sửa `04` |
| DOCREV 2 vòng | `docrev` | Vòng 1 **DOC-CHANGES 0 P1 / 5 P2 / 4 P3** → vá 9 mục → vòng 2 **DOC-OK 0 P1 / 0 P2 / 3 P3** (9/9 phát hiện vòng 1 ĐÓNG). Tệp `docs/reviews/UI-51-docreview.md` (73 dòng). 3 P3 vòng 2 đã được `arch` vá sau đó (P3 không chặn, không kiểm vòng 3) |
| DEC chốt 5 câu mở (M2) | `decider` | **D-397** AQ1(a) giữ alias `.nh-card` ở U51-2, qa migrate selector U51-3 · **D-398** AQ2(a) giữ `jsx-a11y`/`react-hooks` ở `warn`, chỉ nâng L1–L5 · **D-399** AQ3(a) sửa `04` theo thực tế, **không cài gói**, người áp ở U51-n · **D-400** AQ4(a) miễn trừ L3 cho `<select>` trong form GET · **D-401** AQ5(i) class bù giữ pixel, không rebaseline ảnh |
| Registry | ORCH | `U51-1` ✅; hàng `U51-3` bổ sung **`fe`** (nạp `theme.css` + flip `DARK_THEME_ENABLED`) và "27 route thật (37 là kế hoạch)" — sửa trong `agents/state/phien-ui-1.json` rồi `PH sync` |

**Baseline mở phiên (cây sạch `2bc865b`):** link **PASS** — 469 tệp · 1 410 link · 3 011 backtick · 0 chết · mermaid **214 khối / 0 lỗi** · hooks **49/49**. Build/test **bỏ qua có lý do "WP thuần tài liệu" (0 `.cs`, 0 tệp code)** — không chạy `dotnet build`/`dotnet test` ở hàng này.

**Cổng máy đóng phiên (ORCH tự chạy):**

| Lệnh | Exit | Số đo |
|---|---|---|
| `check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/UI-51-docreview.md` | 0 | **DAT** — `verdict=DOC-OK · P1=0 · P2=0` |
| `check-agent-artifact.ps1 -Kind decision … -Id D-397…D-401` | 0 ×5 | **DAT** cả 5 |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | **PASS** — 472 tệp · 1 456 link · 3 039 backtick · 0 chết |
| `npm --prefix tools run check:mermaid` | 0 | **214 khối · 0 lỗi** |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | **49/49 pass** |
| `PH check` (sau `PH sync`) | 0 | **OK: bang khop registry** |
| `git status --porcelain` | — | Chỉ `docs/**` + `agents/state/**` ⇒ **0 tệp code, 0 migration, 0 lockfile, 0 `schema.d.ts`, 0 gói** |

**Tệp đổi của phiên:** `docs/ui/README.md` (mới) · `docs/ui/01-kien-truc-ui.md` (M, §18 + 7 mục) · `docs/inbox/UI-51-de-xuat-04.md` (mới) · `docs/reviews/UI-51-docreview.md` (mới) · `docs/nhanh/decisions.md` (+6 dòng: D-397…D-401) · `docs/agents/hang-doi-xem-lai.md` (+5 dòng) · `docs/agents/bang-phien-ui-1.md` + `agents/state/phien-ui-1.json` (PH) · handover này · `docs/nhanh/07-…` (§13).

## 2. Chưa xong / cắt giữa

**Không cắt giữa.** Việc cố ý để ngoài phiên (không phải dở):

- **`U51-2`…`U51-n`** thuộc WP-51 — phiên kế theo `PH next`.
- **`D-399`**: người sửa `docs/nhanh/04-web-admin-nextjs.md` §1 theo `docs/inbox/UI-51-de-xuat-04.md` ở `U51-n`; `arch`/agent không sửa tệp của người.
- **3 P3 vòng 2** (phân vai `fe` cho U51-3 · R49 trái §18.3 · nhánh AQ1(b)): `arch` đã vá sau khi docreview vòng 2 đóng; không mở vòng 3 (P3 không chặn). Ghi ở §5.

## 3. Migration đã áp

**Không có** — 0 `.cs`, không chạm DB; `DbMigrator` không có gì để áp. Không cần `pg_dump`.

## 4. Quyết định mới

- **`D-397`** — TẠM CHỐT (DEC, M2 `D-327` ⑥, 03/12/2026, N176): `.nh-card` giữ **alias** trên container POS ở `U51-2`; `qa` migrate selector (`04-ban-le.spec.ts:41`, `ui50-pos.test.ts:230-241`) ở `U51-3` rồi mới xoá. `reviewBefore = release · U51-3`.
- **`D-398`** — TẠM CHỐT: không nâng `jsx-a11y`/`react-hooks` lên `error` (9 460 cảnh báo); chỉ nâng L1–L5 khi **số vi phạm ESLint của L1–L5 = 0**. `reviewBefore = release · U51-2`.
- **`D-399`** — TẠM CHỐT: sửa `04` §1 theo thực tế, **không cài** `react-query/nuqs/Recharts/Tiptap/dayjs/shadcn`; người áp bản trong inbox ở `U51-n`. `reviewBefore = release · U51-n`.
- **`D-400`** — TẠM CHỐT: miễn trừ L3 cho native `<select>` trong `<form method="get">` (16 chỗ); 7 select controlled ngoài GET đổi sang `Select`. `reviewBefore = release · U51-2`.
- **`D-401`** — TẠM CHỐT: class bù hình học giữ đúng pixel ở `U51-2`; **không** rebaseline ảnh; không sửa `packages/ui` (`D-380`). `reviewBefore = release · U51-2/U51-3`.
- Kế thừa: `D-327`, `D-330`, `D-331`, `D-344`, `D-347`, `D-349`, `D-351`, `D-361`, `D-373`…`D-375`, `D-380`, `D-387`…`D-396`.

## 5. Nợ / rủi ro

| # | Nợ | Chủ | Ghi chú |
|---|---|---|---|
| 1 | `D-334` checker testplan không đọc BR kiểu `- **BR-01 (…).**` | người/`ops` | Kế thừa; ORCH kiểm tay |
| 2 | `D-335` `pnpm build` EPERM Windows | người/CI | Kế thừa; CI Linux fail-closed |
| 3 | `Y1` launcher gitignored | `ops`/người | `D-339`; worktree sạch tránh được |
| 4 | E2E ⑥ flaky có sẵn | `fe`/`qa` | Kế thừa; không bỏ ca/tăng timeout |
| 5 | `D-396` chuẩn hoá test-only `#18`/`#27` | `qa` | Gỡ khi `U42-4`/`U51-4` có DB tất định |
| 6 | a11y A-05 P2 + A-06…A-08 P3; rev P3×6 | `fe`/`qa`/`ds` | Kế thừa; P1=0 |
| 7 | 3 P3 của docreview vòng 2 | `arch` | **Đã vá** sau vòng 2 (fe ở U51-3, R49, nhánh AQ1(b)); không kiểm vòng 3 |
| 8 | `D-397`…`D-401` chờ người duyệt lô | người | Đã ở `hang-doi-xem-lai.md` |
| 9 | `D-399`: người sửa `04` §1 | người | Ở `U51-n`; bản đề xuất 12 dòng đã sẵn |

**Chờ người** (gom một lần; kế thừa N167–N175 + mới):

| # | Câu | Khuyến nghị (đứng đầu) | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Duyệt `D-365`…`D-401` trước release | **Duyệt theo khuyến nghị** | Đã ghi `decisions.md` + hàng đợi | Dán ở phiên kế |
| 2 | **Merge `tich-hop/ui` → `main`** (`D-358` ③) | **Người mở PR nháp + tự merge** | Agent không merge `main` | PR do người |
| 3 | Sửa checker `D-334` + `Y1` launcher | **Sửa sớm để cổng tự động xanh** | ORCH kiểm tay 24/24 | Dán ở phiên kế |
| 4 | Gốc rễ ảnh `#18`/`#27` (DB tất định) | **`U42-4`/`U51-4`** | `D-396` test-only | Dán ở phiên kế |
| 5 | `D-399`: sửa `04` §1 theo inbox | **Áp nguyên bản 12 dòng** | Bản đề xuất đã có | `U51-n` |
| 6 | Xác nhận `D-397`…`D-401` (TẠM CHỐT M2) | **Duyệt theo khuyến nghị** | Đủ lý do + đường lùi + cổng đỏ | Trước release |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `U51-1` → WP-51 còn `U51-2`…`U51-n`; phiên kế mở `U51-2` (U2 dựng, vai `ds`).**

- `U51-2` (loai `ui`, bước `U2 dựng`, chuỗi `ui-1`): đọc `01` §18.2/§18.3 + `docs/ui/README.md` §3/§5; làm **đúng** ESLint L1–L6 (warn → sửa → error), gỡ `.nh-btn/.nh-input/.nh-table` (giữ alias `.nh-card` theo `D-397`), class bù hình học (`D-401`), miễn trừ select GET (`D-400`); không nâng `jsx-a11y`/`react-hooks` (`D-398`). Điều kiện vào: `probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-51` exit 0.
- Kế thừa nợ §5; `U51-3` đã được bổ sung vai **`fe`** (nạp `theme.css` + flip cờ tối) trong registry.

```text
/chay-phien-code chuoi=ui-1
```

## 7. Trạng thái nhánh

- `feat/ui-wp51-quan-tri` — tạo từ `origin/tich-hop/ui` (`2bc865b`); commit đóng phiên N176 nằm sau `2bc865b`, chứa **9 tệp tài liệu/registry** (§1). **0 tệp code.**
- **Push:** `feat/ui-wp51-quan-tri` lên `origin` (không force). **Chưa** đưa lên `tich-hop/ui` (hàng `U51-1` không phải `dong-wp`; FF chỉ ở `U51-4` khi G6 xanh). **Không** merge `main`, **không** mở PR.

---

**Hàng rào agent** (phiên `N176`):

| Vai | Lượt | LanChan | Cảnh báo | Ghi chú |
|---|---|---|---|---|
| `ux` | 2 (viết README + vá P2-3/P3-7) | 0 | 2 × "ghi ngoài vùng `docs/ui/01-kien-truc-ui.md`" | **Dương tính giả do chạy song song**: tệp `01` do `arch` ghi (đúng vùng); `ux` chỉ tạo/sửa `README.md` |
| `arch` | 5 (gồm 1 lần chạm trần 30 turn trước khi tạo inbox → tiếp tục cùng agent) | 0 | 4 × "thiếu khối JSON cuối" | Hook không đọc được transcript; vai **có** trả khối JSON fenced mỗi lượt |
| `docrev` | 2 (vòng 1 + vòng 2) | 0 | 0 | Shell `read+psql-rollback` nên `hooks.test` do ORCH chạy |
| `decider` | 1 | 0 | 0 | Ghi `D-397`…`D-401` + hàng đợi |

**0 lần ghi lọt vùng thực** (cảnh báo ux là dương tính giả đã đối chiếu nội dung diff §18 = việc `arch`); **0** vai bị chặn dừng.
