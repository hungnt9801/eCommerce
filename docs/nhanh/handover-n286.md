# Handover N286 — chuỗi `gd3-3` / hàng `W28-1` — DỞ DANG: P3 §2 của N285 đã xử lý xong, 3 tài liệu DOC-OK, chờ người ký G2 `SHP-003-arch` (`D-631`)

> Phiên `N286` · chuỗi `gd3-3` · hàng `W28-1` (loại `code`, F0–F2b) · nhánh `feat/gd3-wp28-cod` · ngày 22/12/2026.
> Thuần tài liệu: 0 `.cs`, 0 migration, 0 sửa `.github/**`. Không có câu trả lời mới của người ở lệnh gọi này.

## 1. Đã xong — việc + số đo

Build và test .NET **bỏ qua có lý do**: phiên không đổi `.cs`.

| Lệnh | Exit | Số đo |
|---|---|---|
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-28` | 0 | XANH (đầu và cuối phiên) |
| `pwsh -File tools/agents/check-feature-doc.ps1 -Path docs/features/shipping/shp-003-cod-thu-ho-doi-cod.md -WP14` | 0 | 16/16 mục · 23/23 BR có test · 68 TC · v0.16 · 9 câu `Open` · 0 TODO |
| `check-feature-doc.ps1 … sal-003-state-machine-4-truc.md -WP14` | 1 | **nợ có sẵn** `SAL-003-Q8` (`D-633`): BR-019/021/022 chưa có test + thiếu mục "Đối chiếu mô hình Nhanh"; đỏ như trước phiên, trả ở `W30-1` |
| `check-agent-artifact.ps1 -Kind docreview -Path docs/reviews/SHP-003-n286-docreview.md` | 0 | `DOC-OK` cả 3 tài liệu: 0 P1 · 0 P2 · P3 mới 6 (SRS 2, arch 3, SAL-003 1) |
| `check-agent-artifact.ps1 -Kind decision -Path docs/nhanh/decisions.md` | 0 | DẠT (241 dòng) |
| `pwsh -File tools/kiem-link-tai-lieu.ps1` | 0 | PASS — 0 tham chiếu chết (676 tệp `.md`) |
| `npm --prefix tools run check:mermaid` | 0 | 215 khối, 0 lỗi |
| `node --test .claude/hooks/test/hooks.test.mjs` | 0 | 49/49 pass |
| `pwsh -File tools/agents/phien.ps1 -Chuoi gd3-3 check` | 0 | bảng khớp registry (sau `sync`) |

Việc đã làm (xử lý đúng §2 của handover N285):
- **`ba` — SRS `shp-003` v0.15 → v0.16:** P3 #26 (`§6.2 0309` bỏ "UPDATE … WHERE", ghi xung đột `xmin`), #29 (Q17 ⇒ "§1 bước 3 (b)"), #30 (sơ đồ §4.1: thêm bước giành khoá, INSERT và gọi GHN nằm trong nhánh yêu cầu mới), #31 (thêm `TC-62` (e): đủ trần + số không đổi ⇒ `0304`).
- **`arch` — `SHP-003-arch.md` vòng 4:** P3 #13 (`§3.6 0308` ⇒ bước 9 (e)), #14 (`§2.2 CodApprovalPolicy` + `§7.1 BR-07` theo thứ tự kiểm mới), dòng `0309` đồng bộ với SRS.
- **`ba` — CR-1 `SAL-003` (`sal-003` CR-1.1):** P3 #2 (map Host `Order:0013` ⇒ `409` + ca `TC-28`, theo `D-626` (3)), #3, #4, #5; thêm dòng `SAL-003-Q8` `Open` ở §15.1 (`D-633`).
- **`docrev` — `docs/reviews/SHP-003-n286-docreview.md`** (một báo cáo chung 3 tài liệu; tên đổi vì hook chỉ cho `*-docreview.md`): mọi P3 của vòng trước đóng đúng, 0 mâu thuẫn chéo giữa 3 tệp.
- **Registry:** thêm hàng 👤 `W28-n` (loại `nguoi`, phụ thuộc `T-n`) và `W28-2` phụ thuộc thêm `W28-n`; `PH sync` rồi `PH check` exit 0 (làm đúng nợ §5 #2 của N285).

## 2. Chưa xong / cắt giữa

`W28-1` **chưa `done`**: G2 `SHP-003-arch` thuộc mã đỏ cứng — `D-631` (`ĐỀ XUẤT (DEC)`) cần **người** ký. Tài liệu không còn việc chặn (0 P1, 0 P2).

6 P3 mới của DOCREV (không chặn; **gom sửa một lần** trước hoặc ngay sau chữ ký — sửa sau khi ký làm chữ ký vô hiệu, nên nếu người muốn ký sạch thì chạy một vòng `ba` + `arch` nhỏ trước):

| # | Tài liệu | Việc |
|---|---|---|
| 32 | SRS `shp-003` | `TC-62` (e) và `TC-43` (e) chưa nói 3 yêu cầu trước đã hấp thụ (nếu còn mở thì ra `0313`, không phải `0304`) |
| 33 | SRS `shp-003` | §14.3 DoD (dòng ~1342) mới liệt kê `TC-62` (b)–(d), thiếu (e) |
| 15 | `SHP-003-arch` | §2.2 nói "app service" đếm trần, còn §7.1/§6 ghi `ShipmentCodAdjuster` |
| 16 | `SHP-003-arch` | §6 (dòng ~352) và R9 (~414) còn "CR-1 chưa tạm duyệt", trái `sal-003` và `D-632` |
| 17 | `SHP-003-arch` / `sal-003` | ca map `0013` gọi `TC-28` của `sal-003`, trùng ID `TC-28` của `shp-003` (lát `W28-2c`) — cần đổi ID |
| 6 | `sal-003` | §14.3 DoD còn "27 test case", §14.1 giờ có 28 |

## 3. Migration đã áp

Không có (0 migration, không `pg_dump`).

## 4. Quyết định mới

Không có `D-xx` mới trong phiên này (`D-624`…`D-633` của N285 giữ nguyên). Không có quyết định của người.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | **Người ký G2** `SHP-003-arch` + phần đổi SRS v0.12→v0.16 ngoài `D-599` (`D-624`…`D-630`) — một dòng "Đã duyệt" gắn SHA trong `docs/bien-ban-duyet-gd3-3-wp28-<ngày>.md` (khuôn `bien-ban-duyet-gd3-3-2026-12-22.md`); hoặc mở hàng `thao-luan` kiểu `D-318` | người · trước `W28-2` |
| 2 | Sáu P3 ở §2 (một vòng sửa gộp) | `ba` + `arch` · trước/cùng lúc chữ ký |
| 3 | Nợ QA `D-622` (3): chế độ `Code` của probe nên đọc G2 mã đỏ từ `bien-ban-duyet-gd3-*.md`. Hiện probe exit 0 dù G2 chưa ký ⇒ hàng `W28-n` + `dependsOn` là lớp chặn duy nhất | `qa` · người chọn |
| 4 | `W30-1` trả `SAL-003-Q8` + CR Q17; DoD thêm `check-feature-doc -WP14` `sal-003` exit 0 | `W30-1` |
| 5 | Trước release: lô M4 `D-562`…`D-590`, `D-624`…`D-633`; Q1–Q4, Q9 chờ nhà cung cấp; đường bắt kịp consumer Sales (`D-626` (4)) | người + kế toán |
| 6 | Vượt trần 2 vòng/vai ở `ba` (tổng 5–6 lượt) vì mỗi vòng DOCREV sinh P3 mới — dừng chuỗi P3 ở đây, không gọi vòng thứ 3 | ORCH |

**Chờ người (gom một lần):**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Ký G2 `SHP-003-arch` + phần đổi SRS ngoài `D-599` (kèm chuẩn y `D-624`…`D-630`)? | **Ký** một dòng "Đã duyệt" gắn SHA; 2 DOCREV (SRS, arch) và CR-1 đều 0 P1 · 0 P2; không đổi hành vi tiền so với chữ ký 22/12; migration chỉ thêm; 1 `ProjectReference`; không adapter mô phỏng. Muốn ký sạch tuyệt đối thì cho chạy vòng sửa 6 P3 (§2) trước | P3 N285 đã xong; hàng `W28-n` đã thêm vào registry; không mở `W28-2` | dán sau `/chay-phien-code chuoi=gd3-3`: "đã ký G2 SHP-003 ở <tệp>, SHA <sha>" |
| 2 | `D-626` làm handler Sales trong WP-28 (không hoãn) có ổn không? Hoãn thì phải sửa DoD §14.3 đã ký | **Giữ `D-626`** | `D-626` đã ghi | dán quyết định |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: DỞ DANG `W28-1` (tài liệu DOC-OK, chờ người ký G2) → mở lại `W28-1`.**

- Người đã ký (kèm tệp biên bản): kiểm tệp có dòng "Đã duyệt" cho `SHP-003-arch`; `PH done -Id W28-n -Evidence "<tệp>: duyệt"` rồi `PH done -Id W28-1 -Evidence …`; sau đó `W28-2` mở được.
- Người chưa ký: giữ `W28-1` `dodang`; **không** chạy lát `W28-2` nào, kể cả `W28-2a`; `PH next` sẽ không có hàng khác (mọi hàng sau đều phụ thuộc `W28-5`).
- Người yêu cầu sửa 6 P3 trước: `ba` (SRS #32, #33; `sal-003` #6) → `arch` (#15–#17) → `docrev` kiểm nhanh → trình ký.

Khối câu mở phiên (đúng một):

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

Nhánh `feat/gd3-wp28-cod`; mã cuối: xem `git log -1` (commit đóng `N286`). Đẩy lên `origin/feat/gd3-wp28-cod`; **không** fast-forward vào `tich-hop/gd3-3` (hàng chưa xong), không PR, không `main`, không sửa `.github/**`.

## Hàng rào agent

| Vai | Lượt gọi | Ghi chú |
|---|---|---|
| `ba` | 2 | SRS v0.16; CR-1.1 `sal-003` (đã có 4 lượt ở N285) |
| `arch` | 1 | vòng 4 |
| `docrev` | 2 | 1 vòng kiểm nhanh + 1 lượt sửa đường dẫn chết trong báo cáo của chính nó |
| `decider` · `be` · `fe` · `qa` · `rev` · `ops` | 0 | không có câu mở mới / chưa tới bước |

Cảnh báo ghi ngoài vùng: 0 lọt (`canh-bao.jsonl`: `ngoaiVung` rỗng). Hook chặn một lần: `docrev` ghi tên `SHP-003-docreview-n286.md` (ngoài mẫu `*-docreview.md`) ⇒ đổi tên; ORCH không tự sửa tệp review được (hook ORCH) ⇒ gọi lại `docrev` sửa đường dẫn chết. Hạn mức `/usage`: chưa đo.
