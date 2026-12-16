using System.ComponentModel.DataAnnotations;
using eCommerce.Customers;
using eCommerce.Kernel.Money;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.Validation;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace eCommerce.Loyalty;

/// <summary>
/// **APP SERVICE ĐIỂM THƯỞNG** (`LOY-001` §6.1, `LOY-001-arch` §3.4; `W31-2c`): lượt ① các method ĐỌC; lượt ② 5 method GHI (`Redeem`/`Void`/`Adjust`/`ApproveAdjustment`/`RejectAdjustment`) ủy quyền cho
/// `LoyaltyRedemptionWriter`/`LoyaltyAdjustmentWriter` (lấy qua `LazyServiceProvider` để **không đổi ctor** của lượt ①).
///
/// 🔐 `[Authorize]` ở **CẤP CLASS** (không policy — khuôn `D-471`); **mỗi** method `[Authorize(eCommerceConsts.Permissions.Loyalty.*)]`;
/// 0 `[AllowAnonymous]`. Mọi method là `virtual` (audit/interceptor).
/// 🚫 Các method **ĐỌC** (`Get*`/`Preview`): không `Insert`/`Update`, không khoá phân tán, không `IIdempotencyGuard` — `preview` **không** side effect (SRS §6.1).
/// 📌 Số dư **duy nhất** là `Customer.Points` (qua `ICustomerDirectory`, `D-45` ①); `LoyAccounts` **không** có cột số dư. Số **dùng được** =
/// Σ lô chưa hết hạn (SRS §5.2) — khác `Customer.Points` trong cửa sổ hết hạn chưa quét. Multi-tenant: mọi truy vấn đi qua filter ABP, 0 `IgnoreQueryFilters()`.
/// </summary>
[Authorize]
public class LoyaltyAppService : ApplicationService, ILoyaltyAppService
{
    /// <summary>Trần số tài khoản quét mỗi lần `GET reconciliation` khi không truyền `customerId` (chặn quét vô hạn một request).</summary>
    internal const int TranQuetDoiSoat = 500;

    private readonly IRepository<LoyaltyAccount, Guid> _accounts;
    private readonly IRepository<LoyaltyPointLedgerEntry, Guid> _entries;
    private readonly IRepository<LoyaltyPointCreditLot, Guid> _lots;
    private readonly IRepository<LoyaltyAdjustmentRequest, Guid> _adjustments;
    private readonly IRepository<LoyaltyProgramRule, Guid> _rules;
    private readonly ICustomerDirectory _khach;
    private readonly IAsyncQueryableExecuter _thucThi;
    private readonly IClock _clock;

    public LoyaltyAppService(
        IRepository<LoyaltyAccount, Guid> accounts,
        IRepository<LoyaltyPointLedgerEntry, Guid> entries,
        IRepository<LoyaltyPointCreditLot, Guid> lots,
        IRepository<LoyaltyAdjustmentRequest, Guid> adjustments,
        IRepository<LoyaltyProgramRule, Guid> rules,
        ICustomerDirectory khach,
        IAsyncQueryableExecuter thucThi,
        IClock clock)
    {
        _accounts = accounts;
        _entries = entries;
        _lots = lots;
        _adjustments = adjustments;
        _rules = rules;
        _khach = khach;
        _thucThi = thucThi;
        _clock = clock;
    }

    // ── GET balance ─────────────────────────────────────────────────────────────────────────────────

    [Authorize(eCommerceConsts.Permissions.Loyalty.View)]
    public virtual async Task<LoyaltyBalanceDto> GetBalanceAsync(Guid customerId)
    {
        var khach = await TimKhachAsync(customerId);
        var taiKhoan = await _accounts.FindAsync(a => a.CustomerId == customerId);

        var bay = BayGio();
        var sapHetHan = 0m;
        if (taiKhoan is not null)
        {
            var han = bay.AddDays(LoyaltyConsts.ExpiringSoonWindowDays);
            var lots = await _lots.GetListAsync(l =>
                l.AccountId == taiKhoan.Id && l.RemainingAmount > 0m
                && l.ExpiresAtUtc != null && l.ExpiresAtUtc > bay && l.ExpiresAtUtc <= han);
            sapHetHan = lots.Sum(l => l.RemainingAmount);
        }

        return new LoyaltyBalanceDto
        {
            CustomerId = customerId,
            Balance = khach.Points,
            HasAccount = taiKhoan is not null,
            Status = taiKhoan?.Status.ToString(),
            ExpiringSoon = sapHetHan,
            ExpiringSoonWindowDays = LoyaltyConsts.ExpiringSoonWindowDays
        };
    }

    // ── GET ledger ──────────────────────────────────────────────────────────────────────────────────

    [Authorize(eCommerceConsts.Permissions.Loyalty.View)]
    public virtual async Task<PagedResultDto<LoyaltyLedgerEntryDto>> GetLedgerAsync(GetLoyaltyLedgerInput input)
    {
        Check.NotNull(input, nameof(input));

        // Đồng nhất với balance/preview/reconciliation: khách không tồn tại (hoặc sai tenant) ⇒ `0004`.
        await TimKhachAsync(input.CustomerId);

        var truyVan = (await _entries.GetQueryableAsync()).Where(e => e.CustomerId == input.CustomerId);
        var tong = await _thucThi.CountAsync(truyVan);

        // 🔒 Thứ tự TẤT ĐỊNH (tie-break theo `CreationTime`, `Id`): mặc định `OccurredAtUtc` GIẢM dần (SRS §6.1).
        var sapXep = LaTangDan(input.Sorting, "occurredatutc")
            ? truyVan.OrderBy(e => e.OccurredAtUtc).ThenBy(e => e.CreationTime).ThenBy(e => e.Id)
            : truyVan.OrderByDescending(e => e.OccurredAtUtc).ThenByDescending(e => e.CreationTime).ThenByDescending(e => e.Id);

        var ds = await _thucThi.ToListAsync(sapXep.Skip(input.SkipCount).Take(input.MaxResultCount));

        return new PagedResultDto<LoyaltyLedgerEntryDto>(tong, ds.Select(e => new LoyaltyLedgerEntryDto
        {
            Id = e.Id,
            AccountId = e.AccountId,
            CustomerId = e.CustomerId,
            EntryType = e.EntryType.ToString(),
            AmountDelta = e.AmountDelta,
            BalanceAfter = e.BalanceAfter,
            ReferenceType = e.ReferenceType,
            ReferenceId = e.ReferenceId,
            OccurredAtUtc = e.OccurredAtUtc,
            Note = e.Note
        }).ToList());
    }

    // ── POST preview ────────────────────────────────────────────────────────────────────────────────

    [Authorize(eCommerceConsts.Permissions.Loyalty.View)]
    public virtual async Task<RedeemPreviewDto> PreviewAsync(PreviewRedeemDto input)
    {
        Check.NotNull(input, nameof(input));

        // Tiền tệ: chỉ VND, khác ⇒ NÉM (T2 — không tự quy đổi). Giá trị âm ⇒ `0003` (khoảng hợp lệ).
        if (!string.Equals(input.Currency, Currency.Vnd.Code, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(MoneyErrorCodes.CurrencyMismatch)
                .WithData("expected", Currency.Vnd.Code)
                .WithData("actual", input.Currency);
        }

        if (input.OrderAmount < 0m)
        {
            throw new BusinessException(LoyaltyErrorCodes.InvalidRedeemAmount).WithData("orderAmount", input.OrderAmount);
        }

        var bay = BayGio();
        var khach = await TimKhachAsync(input.CustomerId);

        // Rule hiệu lực theo ngày kinh doanh VN — MỘT hàm dùng chung với cổng (`D-499`); không có ⇒ `0002` (fail-closed, như `redeem`).
        var rule = await LoyaltyRuleLookup.TimAsync(_rules, bay);

        var khaDung = 0m;
        var taiKhoan = await _accounts.FindAsync(a => a.CustomerId == input.CustomerId);
        if (taiKhoan is not null)
        {
            // Tài khoản `Suspended`/`Closed` ⇒ `0009` (cùng guard với cổng — preview phản ánh đúng việc `redeem` sẽ làm).
            taiKhoan.EnsureCanTransact();

            var lots = await _lots.GetListAsync(l => l.AccountId == taiKhoan.Id && l.RemainingAmount > 0m);
            khaDung = LoyaltyLotAllocator.AvailableBalance(lots, bay);
        }

        return new RedeemPreviewDto
        {
            CustomerId = input.CustomerId,
            MaxRedeemable = LoyaltyPointsCalculator.Floor2(khaDung),
            Balance = khach.Points,
            MinRedeemAmount = rule.MinRedeemAmount,
            MaxRedeemPercentOfOrder = rule.MaxRedeemPercentOfOrder
        };
    }

    // ── GET adjustments ─────────────────────────────────────────────────────────────────────────────

    [Authorize(eCommerceConsts.Permissions.Loyalty.Adjust)]
    public virtual async Task<PagedResultDto<LoyaltyAdjustmentRequestDto>> GetAdjustmentsAsync(GetLoyaltyAdjustmentsInput input)
    {
        Check.NotNull(input, nameof(input));

        var truyVan = await _adjustments.GetQueryableAsync();

        if (!string.IsNullOrWhiteSpace(input.Status))
        {
            // Regex của DTO đã chặn giá trị lạ ở biên HTTP; đây là lưới thứ hai khi gọi thẳng trong tiến trình.
            // 🔒 Khớp TÊN tường minh, phân biệt hoa thường (Ordinal): `Enum.TryParse` nhận chuỗi số ("0") và tổ hợp
            // ("Applied,Rejected") nên KHÔNG dùng. Sai ⇒ `AbpValidationException` (⇒ 400, cùng mã với lỗi regex của DTO).
            var trangThai = input.Status switch
            {
                nameof(LoyaltyAdjustmentStatus.PendingApproval) => LoyaltyAdjustmentStatus.PendingApproval,
                nameof(LoyaltyAdjustmentStatus.Approved) => LoyaltyAdjustmentStatus.Approved,
                nameof(LoyaltyAdjustmentStatus.Rejected) => LoyaltyAdjustmentStatus.Rejected,
                nameof(LoyaltyAdjustmentStatus.Applied) => LoyaltyAdjustmentStatus.Applied,
                nameof(LoyaltyAdjustmentStatus.Cancelled) => LoyaltyAdjustmentStatus.Cancelled,
                _ => throw new AbpValidationException(
                    $"Trạng thái yêu cầu điều chỉnh không hợp lệ: '{input.Status}'.",
                    [new ValidationResult("Status không hợp lệ.", [nameof(GetLoyaltyAdjustmentsInput.Status)])])
            };

            truyVan = truyVan.Where(a => a.Status == trangThai);
        }

        if (input.CustomerId is { } khachId)
        {
            truyVan = truyVan.Where(a => a.CustomerId == khachId);
        }

        var tong = await _thucThi.CountAsync(truyVan);

        var sapXep = LaTangDan(input.Sorting, "creationtime")
            ? truyVan.OrderBy(a => a.CreationTime).ThenBy(a => a.Id)
            : truyVan.OrderByDescending(a => a.CreationTime).ThenByDescending(a => a.Id);

        var ds = await _thucThi.ToListAsync(sapXep.Skip(input.SkipCount).Take(input.MaxResultCount));

        return new PagedResultDto<LoyaltyAdjustmentRequestDto>(tong, ds.Select(a => new LoyaltyAdjustmentRequestDto
        {
            Id = a.Id,
            AccountId = a.AccountId,
            CustomerId = a.CustomerId,
            Amount = a.Amount,
            Reason = a.Reason,
            TicketId = a.TicketId,
            Status = a.Status.ToString(),
            RequestedBy = a.RequestedBy,
            DecidedBy = a.DecidedBy,
            CreatedAtUtc = a.CreationTime,
            DecidedAtUtc = a.DecidedAtUtc,
            AppliedAtUtc = a.AppliedAtUtc
        }).ToList());
    }

    // ── GET reconciliation ──────────────────────────────────────────────────────────────────────────

    [Authorize(eCommerceConsts.Permissions.Loyalty.View)]
    public virtual async Task<LoyaltyReconciliationDto> GetReconciliationAsync(Guid? customerId)
    {
        // Danh sách (accountId, customerId) cần kiểm — một khách, hoặc tối đa `TranQuetDoiSoat` tài khoản của tenant.
        List<(Guid? AccountId, Guid CustomerId)> doiTuong;
        var catNgan = false;

        if (customerId is { } mot)
        {
            await TimKhachAsync(mot);
            var tk = await _accounts.FindAsync(a => a.CustomerId == mot);
            doiTuong = [(tk?.Id, mot)];
        }
        else
        {
            var truyVan = (await _accounts.GetQueryableAsync()).OrderBy(a => a.Id).Take(TranQuetDoiSoat + 1);
            var tks = await _thucThi.ToListAsync(truyVan);
            catNgan = tks.Count > TranQuetDoiSoat;
            doiTuong = tks.Take(TranQuetDoiSoat).Select(a => ((Guid?)a.Id, a.CustomerId)).ToList();
        }

        // Σ `RemainingAmount` MỌI lô (gồm lô đã hết hạn chưa quét) theo tài khoản — MỘT truy vấn gộp.
        var idTaiKhoan = doiTuong.Where(d => d.AccountId is not null).Select(d => d.AccountId!.Value).ToList();
        var tongLo = new Dictionary<Guid, decimal>();
        if (idTaiKhoan.Count > 0)
        {
            var loTruyVan = (await _lots.GetQueryableAsync())
                .Where(l => idTaiKhoan.Contains(l.AccountId))
                .GroupBy(l => l.AccountId)
                .Select(g => new { AccountId = g.Key, Tong = g.Sum(x => x.RemainingAmount) });
            foreach (var dong in await _thucThi.ToListAsync(loTruyVan))
            {
                tongLo[dong.AccountId] = dong.Tong;
            }
        }

        var ketQua = new LoyaltyReconciliationDto { CustomerId = customerId, Truncated = catNgan };
        var tongLech = 0m;
        foreach (var (accountId, khachId) in doiTuong)
        {
            var diemSo = (await _khach.TimTheoIdAsync(khachId))?.Points ?? 0m;
            var diemLo = accountId is { } id && tongLo.TryGetValue(id, out var t) ? t : 0m;
            var lech = diemSo - diemLo;
            tongLech += Math.Abs(lech);

            ketQua.CustomersChecked++;
            ketQua.PointsFromDirectory += diemSo;
            ketQua.PointsFromLots += diemLo;

            // Có `customerId` ⇒ luôn trả dòng đó; quét tenant ⇒ chỉ dòng lệch (`!= 0` viết `<`/`>` — không `==` trên số thực, BR-002).
            if (customerId is not null || lech < 0m || lech > 0m)
            {
                ketQua.Items.Add(new LoyaltyReconciliationItemDto
                {
                    CustomerId = khachId,
                    PointsFromDirectory = diemSo,
                    PointsFromLots = diemLo,
                    Difference = lech
                });
            }
        }

        ketQua.Difference = ketQua.PointsFromDirectory - ketQua.PointsFromLots;

        // ③b: `loyalty_reconciliation_difference` = Σ|lệch| của lượt quét TOÀN tenant (không để một lượt tra một khách ghi đè gauge). `!= 0` ⇒ cảnh báo.
        // Lấy telemetry lười (không đổi ctor — khuôn writer); không có (test dựng tay) ⇒ bỏ qua; KHÔNG ném.
        if (customerId is null)
        {
            LazyServiceProvider?.LazyGetService<LoyaltyTelemetry>()?.ChenhLechDoiSoat(tongLech);

            // D-501 Q6: lệch > 0 ⇒ log `Warning` cấp tenant (KHÔNG customerId/PII; gauge không có nhãn tenant). Không bao giờ ném, không đổi kết quả trả về.
            if (tongLech > 0m)
            {
                try
                {
                    Logger.LogWarning(
                        "ĐIỂM THƯỞNG: đối soát toàn tenant lệch {TongLech} điểm trên {SoKhach} khách — tenant {TenantId}. [LOY-RECON]",
                        tongLech, ketQua.CustomersChecked, CurrentTenant?.Id);
                }
                catch
                {
                    // Log là best-effort — nuốt có chủ ý.
                }
            }
        }

        return ketQua;
    }

    // ── Method GHI (lượt ②) — `virtual` (audit log của Host đi qua interceptor); logic ở writer, quyền ở đây ───────────────────────

    private LoyaltyRedemptionWriter GhiLoTieu => LazyServiceProvider.LazyGetRequiredService<LoyaltyRedemptionWriter>();

    private LoyaltyAdjustmentWriter GhiDieuChinh => LazyServiceProvider.LazyGetRequiredService<LoyaltyAdjustmentWriter>();

    /// <summary>
    /// `POST redeem` — header `Idempotency-Key` (thiếu ⇒ `0006`). UoW **không transaction** ở lớp ngoài: bản ghi chống trùng commit ngay
    /// (lượt song song thấy "đang xử lý"); việc ghi điểm chạy trong UoW `requiresNew` + transactional của writer (khuôn Address `NormalizeAsync`).
    /// 🚨 Thuộc tính `[UnitOfWork]` trên app service **chỉ có tác dụng** khi nó là UoW ngoài cùng: gọi qua route **v1** (`LoyaltyController`) thì UoW ambient do
    /// bộ lọc MVC mở TRƯỚC (transactional) ⇒ action controller **phải mang cùng thuộc tính** (`AdjustAsync` — `D-503` Q3; chặn bởi `TC-58`). `redeem` không mở ở v1
    /// (route ABP `/api/app/loyalty/redeem` đi thẳng vào app service nên thuộc tính ở đây đủ).
    /// </summary>
    [Authorize(eCommerceConsts.Permissions.Loyalty.Redeem)]
    [UnitOfWork(isTransactional: false)]
    public virtual Task<LoyaltyRedemptionDto> RedeemAsync(RedeemPointsDto input)
        => GhiLoTieu.RedeemAsync(input);

    /// <summary>`POST …/void` — UoW `requiresNew` do writer mở (`D-164`); 🔐 `Loyalty.Redeem`.</summary>
    [Authorize(eCommerceConsts.Permissions.Loyalty.Redeem)]
    public virtual Task<LoyaltyRedemptionDto> VoidAsync(Guid id, VoidRedeemDto input)
        => GhiLoTieu.VoidAsync(id, input);

    /// <summary>
    /// `POST adjust` — 🔐 `Loyalty.Adjust`. Cùng khuôn UoW như <see cref="RedeemAsync"/> (idempotency `LoyaltyAdjustment:{t}:{c}:{ticketId}`) **và** route v1
    /// `LoyaltyController.AdjustAsync` mang `[UnitOfWork(isTransactional: false)]` y hệt (`D-503` Q3, `TC-58`).
    /// </summary>
    [Authorize(eCommerceConsts.Permissions.Loyalty.Adjust)]
    [UnitOfWork(isTransactional: false)]
    public virtual Task<LoyaltyAdjustmentRequestDto> AdjustAsync(AdjustPointsDto input)
        => GhiDieuChinh.AdjustAsync(input);

    /// <summary>`POST adjustments/{id}/approve` — 🔐 `Loyalty.Adjust.Approve`.</summary>
    [Authorize(eCommerceConsts.Permissions.Loyalty.AdjustApprove)]
    public virtual Task<LoyaltyAdjustmentRequestDto> ApproveAdjustmentAsync(Guid id)
        => GhiDieuChinh.ApproveAsync(id);

    /// <summary>`POST adjustments/{id}/reject` — 🔐 `Loyalty.Adjust.Approve`.</summary>
    [Authorize(eCommerceConsts.Permissions.Loyalty.AdjustApprove)]
    public virtual Task<LoyaltyAdjustmentRequestDto> RejectAdjustmentAsync(Guid id, RejectAdjustmentDto input)
        => GhiDieuChinh.RejectAsync(id, input);

    // ── Helpers ─────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Khách phải tồn tại (đúng tenant, chưa xoá mềm) — ngược lại `0004` (404).</summary>
    private async Task<CustomerDto> TimKhachAsync(Guid customerId)
        => await _khach.TimTheoIdAsync(customerId)
           ?? throw new BusinessException(LoyaltyErrorCodes.AccountNotFound).WithData("customerId", customerId);

    /// <summary>Giờ máy (UTC) — **chỉ** cho các phép "bây giờ" của đường đọc (hạn lô, rule hôm nay); khác mốc chứng từ của cổng ghi.</summary>
    private DateTime BayGio() => _clock.Now.ToUniversalTime();

    /// <summary>`Sorting` kiểu ABP `"Field [asc|desc]"`: chỉ nhận **đúng một** trường whitelist; `asc` ⇒ tăng dần, mọi giá trị khác ⇒ mặc định giảm dần.</summary>
    private static bool LaTangDan(string? sorting, string truongHopLe)
    {
        if (string.IsNullOrWhiteSpace(sorting))
        {
            return false;
        }

        var phan = sorting.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return phan.Length == 2
               && string.Equals(phan[0], truongHopLe, StringComparison.OrdinalIgnoreCase)
               && string.Equals(phan[1], "asc", StringComparison.OrdinalIgnoreCase);
    }
}
