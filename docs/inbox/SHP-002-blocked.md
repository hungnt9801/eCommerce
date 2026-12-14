# SHP-002 — phần bị chặn (N257, WP-21 bước F5, vai `ba`)

> ✅ **ĐÃ GIẢI QUYẾT (N257, vai `arch`):** 6 chỗ dưới đã áp vào `docs/features/shipping/SHP-002-arch.md` vòng 8 (khớp SRS v0.4.19):
> §5.3 đoạn "Mỗi vận đơn" (đoạn con "Cờ xác nhận cuối") + hàng outcome cờ `false` + ghi chú hàng `IgnoredStale`; §5.4 bước 2 "giới hạn đã biết";
> §5.6 kiểm đầu vào + mốc kẹp + ngoại lệ #14; §7 bảng "Việc đầu tiên" hàng masker `W21-2a`. Kèm: §5.2 bước 4, §8 P4, §10 vòng 8.
> 0 hợp đồng liên module, 0 migration. ORCH xoá tệp này khi đóng phiên.

**Chặn ở đâu:** `docs/features/shipping/SHP-002-arch.md` — `.claude/scopes.json` vai `ba` có `deny: docs/features/**/*-arch.md`.
SRS `shp-002` đã lên v0.4.19 (áp `D-550`/`D-551`/`D-552`). Phần arch dưới đây chuyển cho vai **`arch`** (hoặc ORCH giao lại).

**Đã đọc:** arch :360-427 (§5.3–§5.6), :468-477 (bảng việc đầu tiên của `be`).

| Chỗ (arch) | Sửa thành | Nguồn |
|---|---|---|
| §5.3 bảng outcome, thêm hàng trước hàng "áp được" (:395) | "đối soát `Delivered`/`Returned` với mã có `IsConfirmedByCarrier = false` ⇒ `ApplyProviderEvent(target, Pull, …)` — `Unchanged` (có lệch khác ⇒ `DiscrepancyFound`); 0 `ConfirmedAtUtc`, 0 ETO Delivered/Returned, dòng sổ `PendingConfirmation`, `MappedStatus = target`, log `Warning`" | `D-550` (2) |
| §5.3 đoạn "Mỗi vận đơn" (:365) | thêm: mapper trả `CarrierStatusResolution(InternalStatus, IsConfirmedByCarrier)?` cùng một dòng; đích `Delivered`/`Returned` cờ `false` ⇒ nguồn `Pull` | `D-550` (1)(2) |
| §5.3 hàng `IgnoredStale` (:396) | ghi chú: đối soát `Delivered`/`Returned` cờ `true` khi chưa hấp thụ **không** bị `IgnoredStale` (ngoại lệ #14) | `D-551` C2 |
| §5.6 (:423) | #14 dùng mốc `min(providerOccurredAtUtc, receivedAtUtc)`; bỏ qua #14 khi `source == Reconciliation ∧ target ∈ {Delivered, Returned} ∧ !IsAbsorbing(from)`; `Kind = Local` ⇒ `ArgumentException`; `LastProviderEventAtUtc` chỉ tiến khi mốc lớn hơn; bên gọi log `Warning` khi lệch > 5 phút | `D-551` |
| §5.4 (sau bước 2, :405) | "giới hạn đã biết: chặn đầu hàng — nợ `D-552`, chủ `be`" + hướng keyset `(ReceivedAtUtc, Id)`, `MaxTrangMoiNhip` | `D-552` B1 |
| bảng :474 (masker `W21-2a`) | thêm: duyệt cây `System.Text.Json` cho thân JSON (khoá nhạy cảm ⇒ cả giá trị `"***"`), regex là dự phòng | `D-552` A1 |
| cùng chỗ :474 | tập khoá nhóm tên nhận dạng số nhiều (`names?`, `full_?names?`, `«vai»_?names?`) | `D-553` |

**Cần gì:** ORCH gọi vai `arch` sửa 6 chỗ trên. Không cần quyết định mới.
