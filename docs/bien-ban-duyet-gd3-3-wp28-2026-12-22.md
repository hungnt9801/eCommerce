# Biên bản duyệt chuỗi gd3-3 — WP-28 (`SHP-003`): thiết kế ARCH (G2) + phần đổi SRS v0.12→v0.16

- Ngày: 22/12/2026 · Chuỗi `gd3-3` · Hàng `W28-n` (`D-631`) · Nhánh `feat/gd3-wp28-cod`, commit `b88d2788`
- Căn cứ: `D-114` (M4, R3-3), `D-561`, `D-599`, `D-631`; chữ ký nghiệp vụ trước: [biên bản 22/12](bien-ban-duyet-gd3-3-2026-12-22.md) dòng `SHP-003`
- Đối chiếu: [DOCREV N286](reviews/SHP-003-n286-docreview.md) (`DOC-OK`, 0 P1 · 0 P2 cho cả 3 tài liệu) · [DOCREV arch](reviews/SHP-003-arch-docreview.md)
- Ký ở đây cho phép **code** WP-28 (mọi lát `W28-2a`…`W28-2f`); điều kiện ở cột "Điều kiện còn giữ" vẫn chặn **release**.

| MÃ | Tài liệu | Kết luận | Điều kiện còn giữ (trước release) | Người ký | Ngày |
|---|---|---|---|---|---|
| SHP-003 | [SHP-003-arch](features/shipping/SHP-003-arch.md) vòng 4 · [shp-003](features/shipping/shp-003-cod-thu-ho-doi-cod.md) v0.16 · [review](reviews/SHP-003-n286-docreview.md) | Đã duyệt | Chuẩn y `D-624`…`D-630` (giữ `D-626`: handler Sales làm trong WP-28); 6 P3 của DOCREV N286 (#32, #33, #15, #16, #17, #6) **được sửa ở lát `W28-2a` không cần ký lại**, với điều kiện chỉ sửa chữ — không đổi hành vi, BR, mã lỗi, ngưỡng/trần hay số tiền; lô M4 `D-624`…`D-633`; Q1–Q4, Q9 chờ nhà cung cấp (fail-closed `0101`); `pg_dump` trước khi áp migration; API production cấm | NTH | 22/12/2026 |
| SAL-003 | [sal-003](features/sales/sal-003-state-machine-4-truc.md) CR-1.1 (`Order.CapNhatCodTheoVanDon`, `eCommerce:Order:0013` ⇒ `409`) | Đã duyệt | Chỉ phần CR-1.1 (`D-632`); nợ `D-633` (`check-feature-doc -WP14` của `sal-003`) trả ở `W30-1`, trước release | NTH | 22/12/2026 |

Người duyệt: NTH — 22/12/2026
