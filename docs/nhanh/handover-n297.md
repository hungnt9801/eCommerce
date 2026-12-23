# Handover N297 — chuỗi `gd3-3` / hàng `W30-n` + `W30-1` — người đã ký G2 `SAL-006`, mở đường cho `W30-2`

> Phiên `N297` · WP-30 (`SAL-006` RMA đơn giao vận) · nhánh `feat/gd3-wp30-rma` · ngày 24/12/2026. 0 tệp `.cs`, 0 migration.

## 1. Đã xong — việc + số đo

Baseline (cục bộ, Windows, trên `8b06bbb5` + thay đổi chỉ ở tài liệu):

| Lệnh | Kết quả |
|---|---|
| `dotnet build eCommerce.slnx --no-incremental` | exit 0 · 0 error, 8 warning (bằng N296) |
| `dotnet test test/eCommerce.Tests --no-build` | 5629/5629 |
| `node --test .claude/hooks/test/hooks.test.mjs` | 49/49 |
| `npm --prefix tools run check:mermaid` | 215 khối, 0 lỗi |
| `pwsh -File tools/probe-cong-tai-lieu.ps1 -CheDo Code -WP WP-30` | exit 0 |
| `check-agent-artifact.ps1 -Kind docreview` (`SAL-006`, `SAL-006-arch`) | đạt, `DOC-OK` 0 P1 0 P2 |
| `check-feature-doc.ps1 -WP14` (SRS `SAL-006`) | exit 0 |
| `check-agent-artifact.ps1 -Kind decision` | đạt |

Không chạy: `test/eCommerce.IntegrationTests`, FE, `kiem-tat-ca.ps1` (0 tệp mã đổi; cổng G3 thuộc `W30-2`).

| Việc | Kết quả |
|---|---|
| `W30-n` | xong — [biên bản 24/12](../bien-ban-duyet-gd3-3-wp30-2026-12-24.md): `SAL-006` (arch vòng 4 + SRS v1.12, SHA `19c24210`) và CR-2/CR-3 `SAL-003` "Đã duyệt" |
| Tài liệu sau chữ ký | `git diff 19c24210 8b06bbb5 -- docs/features` rỗng: bản ký là bản đang dùng |
| `W30-1` | xong (F0–F2b) |

## 2. Chưa xong / cắt giữa

Không có việc dở. WP-30 còn `W30-2` → `W30-5`; chưa lát nào có code.

## 3. Migration đã áp

Không có.

## 4. Quyết định mới

| `D-xx` | Nội dung | Trạng thái |
|---|---|---|
| `D-658` | ký G2; chọn (a) cả sáu câu `AQ1/3/4/7/8/10` (`AQ10` trả lời `D-653`); đồng ý sáu thay đổi §10.1 | ĐÃ CHỐT (người) |
| `D-659` | `AQ12`: thao tác kết luận khoản hoàn chưa rõ làm trong `PaymentHub`, có chứng từ cổng, trước release | ĐÃ CHỐT (người) |
| `D-660` | bước 16: tối ưu bảng, giữ ngưỡng, `D-415` không đổi | ĐÃ CHỐT (người) |

`D-650`…`D-657` vẫn thuộc lô M4: các dòng `TẠM CHỐT` giữ nguyên trạng thái tới khi người duyệt lô.

## 5. Nợ / rủi ro

| # | Nợ | Chủ · hạn |
|---|---|---|
| 1 | `tools/kiem-e2e.ps1` phải sửa ở lát `2a`, `2c`, `2e` (arch §6); `be` không ghi được tệp này ⇒ gọi `ops` cùng lát | ORCH · `W30-2` |
| 2 | `AQ13`: có đặt `Sales:Workers:Enabled = true` trong `appsettings.Development.json` không (`D-534`) | `decider` · trước lát `2f` |
| 3 | Điều kiện chặn release theo biên bản: `AQ4` để tắt tới khi đủ 5 điều kiện; `AQ7` nhóm 3; `AQ8` (không tắt `Returns.RequireGoodsReceipt` trước khi xong); `AQ10` phát hành cùng nút `W30-3`; mỗi shop có luật điểm; lô M4; nợ `D-655` | theo biên bản · trước release |
| 4 | Biên bản ghi nợ `D-633` là "trả trước release", handover N296 §1 ghi đã trả ở N296 (`check-feature-doc` exit 0) | đối chiếu khi soạn biên bản release |
| 5 | `AQ12` (`D-659`): phần sửa tài liệu `PAY-001` chưa được ký (`PAY-*` đỏ cứng) ⇒ BA soạn rồi trình người riêng | BA + người · trước release |
| 6 | `AQ11`: gọi thẳng `HoanTienAsync` có thể hoàn hai lần; không nằm trong biên bản | BA `PAY-001` + `decider` · trước release |
| 7 | Bước 16 (`D-660`): việc tối ưu bảng chưa có hàng/hạn. `W30-5` chạy G6 nên có thể đỏ ở bước này | chờ người (bảng dưới) |
| 8 | SRS, arch `SAL-006` và `sal-003` còn nhãn "chờ người ký" dù đã ký; căn cứ đúng là biên bản + `D-658`. Không sửa ở phiên này để bản ký giữ nguyên | BA · gộp với nợ tài liệu trước release |
| 9 | Nợ còn lại của [`handover-n296.md`](handover-n296.md) §5 (#5, #6, #7, #8) | như đã ghi |

**Chờ người:**

| # | Câu | Khuyến nghị | Việc đã làm tiếp | Trả lời bằng cách nào |
|---|---|---|---|---|
| 1 | Việc tối ưu bảng (bước 16, `D-660`) xếp lúc nào? | **Làm trước `W30-5`**, thành một việc riêng của `ops`/`fe`, để G6 của WP-30 không đỏ vì flake | đã ghi `D-660` | dán sau lệnh mở phiên: "bước 16: trước W30-5" hoặc mốc khác |

## 6. Việc đầu tiên của phiên sau

**Trạng thái phiên: XONG `W30-1` → mở `W30-2` (WP-30).**

- Lát đầu `2a` theo [`SAL-006-arch`](../features/sales/SAL-006-arch.md): migration duy nhất của WP; `pg_dump` trước khi áp.
- Lát `2a` sửa cả `tools/kiem-e2e.ps1` (nợ #1).

```text
/chay-phien-code chuoi=gd3-3
```

## 7. Trạng thái nhánh

`feat/gd3-wp30-rma`, đẩy lên `origin` cuối phiên (SHA: `git log -1`). `tich-hop/gd3-3` không đổi. Không PR, không `main`.

## Hàng rào agent

| Vai | Lượt | Ghi chú |
|---|---|---|
| `decider` | 1 | `D-658`…`D-660`; gỡ `D-653` khỏi hàng đợi chờ |
| `ba` · `arch` · `docrev` · `be` · `fe` · `qa` · `rev` · `ops` | 0 | |

`artifacts/agents/canh-bao.jsonl` không có dòng mới ngày 24/12.
