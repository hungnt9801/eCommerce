using System.Reflection;
using System.Text.RegularExpressions;
using eCommerce.Kernel.Events;
using eCommerce.Permissions;
using eCommerce.ShippingHub;
using eCommerce.ShippingHub.Carriers;
using eCommerce.ShippingHub.Events;
using eCommerce.ShippingHub.Shipments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Uow;

namespace eCommerce.ShippingHub.Tests;

/// <summary>
/// `SHP-001` lát `W20-2f-1` (phiên `N239`, vai `qa`) — phần ĐƠN VỊ THUẦN của lát (không DB/UoW): TC-71 (<c>CanCancel</c>), TC-74 (hàm thuần <c>CarrierAddressModels</c>),
/// TC-76 (reflection 3 ETO), TC-77 (factory <c>Cancelled</c>), TC-78 (<c>AggregateVersion</c>), TC-79 (phần reflection <c>GetShipmentsInput</c>), TC-08 (phần quét app service),
/// TC02b (permission 20 ↔ 20). Phần cần dựng <c>ShipmentAppService</c> đầy đủ (DB/UoW/outbox) để lát <c>2f-2</c>/<c>2h</c> — xem <c>docs/tests/SHP-001-testplan.md</c> mục <c>W20-2f-1</c>.
/// </summary>
public class ShippingHubLat2f1Tests
{
    private static readonly DateTime Moc = new(2026, 12, 13, 8, 0, 0, DateTimeKind.Utc);

    // ═════════════════════════ hạ tầng ═════════════════════════

    private static Shipment NewDraft()
    {
        var orderId = Guid.NewGuid();
        return new Shipment(Guid.NewGuid(), tenantId: null, orderId, "DH-001", 1, "pos", "ghn",
            ShipmentCodes.TaoClientOrderCode(orderId, 1), codAmount: 250000m, codCurrency: "VND", Moc);
    }

    private static void Dat(Shipment s, string thuocTinh, object? giaTri)
        => typeof(Shipment).GetProperty(thuocTinh, BindingFlags.Public | BindingFlags.Instance)!.SetValue(s, giaTri);

    private static Shipment DangSubmitting()
    {
        var s = NewDraft();
        s.ApplyCreateSubmitting(ShipmentStatus.Draft, 5);
        return s;
    }

    private static Shipment DaCreated()
    {
        var s = DangSubmitting();
        s.ApplyCreateSucceeded("GHN-1", 25000m, "VND");
        return s;
    }

    private static ShipmentCreateAttempt AttemptHuy(Shipment s, DateTime luc)
        => new(Guid.NewGuid(), null, s.Id, 0, s.ClientOrderCode, ShipmentAttemptResult.Cancelled, null, null, null, new string('a', 64), 12, "corr", luc);

    private static string GocRepo() => ShippingHubHamThuanTests.GocRepo();

    /// <summary>Dòng mã (bỏ chú thích `//`, `///`) của mọi tệp `.cs` dưới `modules/ShippingHub` (trừ obj/bin) — dạng (tên tệp, dòng).</summary>
    private static IEnumerable<(string Tep, string Dong)> MaNguonModule()
    {
        var goc = Path.Combine(GocRepo(), "modules", "ShippingHub");
        var tep = Directory.GetFiles(goc, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .ToList();
        Assert.True(tep.Count >= 20, "quét rỗng: phải thấy ≥ 20 tệp .cs của ShippingHub"); // điểm đo có tồn tại
        foreach (var f in tep)
        {
            foreach (var l in File.ReadAllLines(f))
            {
                if (!l.TrimStart().StartsWith("//", StringComparison.Ordinal))
                    yield return (Path.GetFileName(f), l);
            }
        }
    }

    // ═════════════════════════ TC-74 (a) — CarrierAddressModels ═════════════════════════

    public static TheoryData<CarrierAddressModel, CarrierAddressModel, bool> BangTuongThich => new()
    {
        { CarrierAddressModel.TwoLevel, CarrierAddressModel.TwoLevel, true },
        { CarrierAddressModel.TwoLevel, CarrierAddressModel.ThreeLevel, false },
        { CarrierAddressModel.TwoLevel, CarrierAddressModel.Both, true },
        { CarrierAddressModel.ThreeLevel, CarrierAddressModel.TwoLevel, false },
        { CarrierAddressModel.ThreeLevel, CarrierAddressModel.ThreeLevel, true },
        { CarrierAddressModel.ThreeLevel, CarrierAddressModel.Both, true },
        { CarrierAddressModel.Both, CarrierAddressModel.TwoLevel, false },
        { CarrierAddressModel.Both, CarrierAddressModel.ThreeLevel, false },
        { CarrierAddressModel.Both, CarrierAddressModel.Both, true },
    };

    [Theory]
    [MemberData(nameof(BangTuongThich))]
    public void TC74a_TuongThich_bang_chan_ly_3x3_dung_khi_bang_nhau_hoac_hang_Both(CarrierAddressModel cauHinh, CarrierAddressModel hang, bool mongDoi)
    {
        Assert.Equal(mongDoi, CarrierAddressModels.TuongThich(cauHinh, hang));

        if (mongDoi)
        {
            CarrierAddressModels.EnsureTuongThich("ghn", cauHinh, hang); // không ném
        }
        else
        {
            var ex = Assert.Throws<BusinessException>(() => CarrierAddressModels.EnsureTuongThich("ghn", cauHinh, hang));
            Assert.Equal(ShippingHubErrorCodes.CarrierNotConfigured, ex.Code);
            Assert.Equal("ghn", ex.Data["provider"]);
            Assert.Equal(cauHinh.ToString(), ex.Data["addressModel"]);
            Assert.Equal(hang.ToString(), ex.Data["supportedAddressModel"]);
        }
    }

    [Fact]
    public void TC74a_bang_phu_du_moi_cap_enum_9_cap()
        => Assert.Equal(Enum.GetValues<CarrierAddressModel>().Length * Enum.GetValues<CarrierAddressModel>().Length, BangTuongThich.Count);

    // ═════════════════════════ TC-71 — ShipmentDto.CanCancel ═════════════════════════

    [Fact]
    public void TC71_i_ToDto_CanCancel_bang_CoTheHuy_moi_to_hop_Status_x_LastProviderEvent_x_PendingConfirm()
    {
        var soCa = 0;
        foreach (var status in Enum.GetValues<ShipmentStatus>())
        {
            foreach (var coSuKien in new[] { false, true })
            {
                foreach (var coCho in new[] { false, true })
                {
                    var s = NewDraft();
                    Dat(s, nameof(Shipment.Status), status);
                    Dat(s, nameof(Shipment.LastProviderEventAtUtc), coSuKien ? Moc : null);
                    Dat(s, nameof(Shipment.PendingConfirmStatus), coCho ? ShipmentStatus.PickedUp : null);

                    Assert.Equal(s.CoTheHuy(), ShipmentDtoMapper.ToDto(s).CanCancel);
                    soCa++;
                }
            }
        }

        Assert.Equal(Enum.GetValues<ShipmentStatus>().Length * 4, soCa);

        // điểm đo có nghĩa: cả hai giá trị true/false đều xuất hiện, và các mốc SRS
        var draft = NewDraft();
        Assert.True(ShipmentDtoMapper.ToDto(draft).CanCancel);                       // Draft ⇒ true
        Assert.False(ShipmentDtoMapper.ToDto(DangSubmitting()).CanCancel);           // Submitting ⇒ false
        Assert.True(ShipmentDtoMapper.ToDto(DaCreated()).CanCancel);                 // Created sạch ⇒ true
        var coSuKienHang = DaCreated();
        Dat(coSuKienHang, nameof(Shipment.LastProviderEventAtUtc), Moc);
        Assert.False(ShipmentDtoMapper.ToDto(coSuKienHang).CanCancel);               // Created + sự kiện ⇒ false
    }

    [Fact]
    public void TC71_ii_ShipmentDto_co_CanCancel_bool_va_KHONG_lo_LastProviderEventAtUtc_PendingConfirmStatus()
    {
        var p = typeof(ShipmentDto).GetProperty("CanCancel", BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(p);
        Assert.Equal(typeof(bool), p!.PropertyType);
        Assert.Null(typeof(ShipmentDto).GetProperty(nameof(Shipment.LastProviderEventAtUtc)));
        Assert.Null(typeof(ShipmentDto).GetProperty(nameof(Shipment.PendingConfirmStatus)));
    }

    [Fact]
    public void TC71_iii_CanCancel_duoc_gan_o_DUNG_MOT_ham_ShipmentDtoMapper_va_ShipmentDto_chi_duoc_dung_o_do()
    {
        var gan = MaNguonModule().Where(x => Regex.IsMatch(x.Dong, @"\bCanCancel\s*=(?!=)", RegexOptions.CultureInvariant)).ToList();
        Assert.Single(gan);
        Assert.Equal("ShipmentDtoMapper.cs", gan[0].Tep);

        var dung = MaNguonModule().Where(x => Regex.IsMatch(x.Dong, @"\bnew\s+ShipmentDto\s*(\(|\{|$)", RegexOptions.CultureInvariant)).Select(x => x.Tep).Distinct().ToList();
        Assert.Equal(new[] { "ShipmentDtoMapper.cs" }, dung);
    }

    // ═════════════════════════ ShipmentEtoFactory — mọi kết cục của ShipmentFailureMapper ═════════════════════════

    private static CarrierCreateShipmentResult R(bool success, bool already, string? tracking, decimal? fee, string? currency, string? failureCode, CarrierFailureKind kind)
        => new(success, already, tracking, fee, currency, SlaDueAtUtc: null, ProviderServiceId: null, failureCode, kind, FailureMessage: null);

    [Fact]
    public void BR026_Factory_dung_duoc_cho_MOI_ket_cuc_cua_ShipmentFailureMapper_Created_hoac_Failed_dung_khop_outcome()
    {
        var failureCodes = new string?[] { null, "", "eCommerce:Shipping:0999", ShippingHubErrorCodes.CarrierRejected, ShippingHubErrorCodes.CarrierNotConfigured };
        var kinds = Enum.GetValues<CarrierFailureKind>().Append((CarrierFailureKind)99).ToArray();
        var trackings = new string?[] { null, "", "  ", "GHN-OK", new string('x', 65) };
        var fees = new decimal?[] { null, -1m, 0m, 25000m };
        var currencies = new string?[] { null, "VND", "vnd" };

        var ketCuc = new List<ShipmentCreateOutcome> { ShipmentFailureMapper.Map(null) };
        foreach (var success in new[] { false, true })
            foreach (var already in new[] { false, true })
                foreach (var t in trackings)
                    foreach (var f in fees)
                        foreach (var c in currencies)
                            foreach (var fc in failureCodes)
                                foreach (var k in kinds)
                                    ketCuc.Add(ShipmentFailureMapper.Map(R(success, already, t, f, c, fc, k)));

        var soThanhCong = 0;
        var soThatBai = 0;
        foreach (var o in ketCuc)
        {
            var s = DangSubmitting();
            if (o.LaThanhCong)
            {
                s.ApplyCreateSucceeded(o.ProviderTrackingCode!, o.Fee!.Value, o.FeeCurrency!);
                var eto = ShipmentEtoFactory.Created(s, "corr");
                Assert.Equal(o.ProviderTrackingCode, eto.ProviderTrackingCode);
                Assert.Equal(0, decimal.Compare(o.Fee!.Value, eto.ShippingFee));
                Assert.Equal("1:0", eto.AggregateVersion);
                Assert.Throws<InvalidOperationException>(() => ShipmentEtoFactory.Failed(s, o, "corr")); // outcome thành công ⇒ Failed ném
                soThanhCong++;
            }
            else
            {
                s.ApplyCreateFailed(o.FailureCode!, "ly do");
                var eto = ShipmentEtoFactory.Failed(s, o, "corr");
                Assert.Equal(o.FailureCode, eto.FailureCode);
                Assert.Equal(o.EtoKind, eto.FailureKind);
                Assert.Equal(1, eto.AttemptCount);
                Assert.Equal("1:12", eto.AggregateVersion);
                Assert.Throws<InvalidOperationException>(() => ShipmentEtoFactory.Created(s, "corr")); // SubmitFailed ⇒ Created ném
                soThatBai++;
            }
        }

        Assert.True(soThanhCong > 10 && soThatBai > 10, $"điểm đo rỗng: thành công={soThanhCong}, thất bại={soThatBai}");
    }

    // ═════════════════════════ TC-77 (phần hàm thuần) — Cancelled ═════════════════════════

    [Fact]
    public void TC77_Cancelled_CancelledAtUtc_bang_OccurredAtUtc_cua_dong_attempt_huy_va_khong_dung_dong_ho()
    {
        var s = DaCreated();
        s.ApplyCancel(ShipmentStatus.Created);
        var luc = new DateTime(2026, 12, 13, 9, 30, 15, DateTimeKind.Utc);

        var eto = ShipmentEtoFactory.Cancelled(s, AttemptHuy(s, luc), "corr-1");

        Assert.Equal(luc, eto.CancelledAtUtc);
        Assert.Equal(s.Id, eto.ShipmentId);
        Assert.Equal(s.OrderId, eto.OrderId);
        Assert.Equal(s.ProviderCode, eto.ProviderCode);
        Assert.Equal("corr-1", eto.CorrelationId);
        Assert.Equal(ShipmentEtoFactory.AggregateVersion(s), eto.AggregateVersion);
        Assert.Equal("1:9", eto.AggregateVersion);
    }

    [Fact]
    public void TC77_Cancelled_NEM_InvalidOperationException_khi_sai_trang_thai_Result_hoac_ShipmentId()
    {
        var daHuy = NewDraft();
        daHuy.ApplyCancel(ShipmentStatus.Draft);
        var attempt = AttemptHuy(daHuy, Moc);

        // sai trạng thái: Shipment chưa Cancelled
        var chuaHuy = DaCreated();
        Assert.Throws<InvalidOperationException>(() => ShipmentEtoFactory.Cancelled(chuaHuy, AttemptHuy(chuaHuy, Moc), null));

        // sai Result: dòng attempt không phải Cancelled
        var attemptSaiResult = new ShipmentCreateAttempt(Guid.NewGuid(), null, daHuy.Id, 1, daHuy.ClientOrderCode, ShipmentAttemptResult.TransientFailure,
            null, "eCommerce:Shipping:0103", null, new string('a', 64), 5, null, Moc);
        Assert.Throws<InvalidOperationException>(() => ShipmentEtoFactory.Cancelled(daHuy, attemptSaiResult, null));

        // sai ShipmentId: dòng huỷ của Shipment khác
        var khac = NewDraft();
        Assert.Throws<InvalidOperationException>(() => ShipmentEtoFactory.Cancelled(daHuy, AttemptHuy(khac, Moc), null));

        // đối chứng: đúng cả ba ⇒ dựng được
        Assert.Equal(Moc, ShipmentEtoFactory.Cancelled(daHuy, attempt, null).CancelledAtUtc);
        Assert.Equal("0:9", ShipmentEtoFactory.Cancelled(daHuy, attempt, null).AggregateVersion); // Draft huỷ: chưa gọi hãng ⇒ 0
    }

    // ═════════════════════════ TC-78 — AggregateVersion ═════════════════════════

    [Theory]
    [InlineData(0, ShipmentStatus.Created, "0:0")]
    [InlineData(0, ShipmentStatus.Draft, "0:10")]
    [InlineData(1, ShipmentStatus.Submitting, "1:11")]
    [InlineData(3, ShipmentStatus.SubmitFailed, "3:12")]
    [InlineData(10, ShipmentStatus.Cancelled, "10:9")]
    [InlineData(2, ShipmentStatus.Created, "2:0")]
    public void TC78_AggregateVersion_dung_dinh_dang_SubmitAttemptCount_hai_cham_Status_so(int soLan, ShipmentStatus status, string mongDoi)
    {
        var s = NewDraft();
        Dat(s, nameof(Shipment.SubmitAttemptCount), soLan);
        Dat(s, nameof(Shipment.Status), status);

        Assert.Equal(mongDoi, ShipmentEtoFactory.AggregateVersion(s));
        Assert.Equal($"{s.SubmitAttemptCount}:{(int)s.Status}", ShipmentEtoFactory.AggregateVersion(s));
    }

    [Fact]
    public void TC78_ba_ETO_mang_cung_gia_tri_AggregateVersion_cua_Shipment_ma_chung_dung_tu()
    {
        var created = DaCreated();
        Assert.Equal(ShipmentEtoFactory.AggregateVersion(created), ShipmentEtoFactory.Created(created, null).AggregateVersion);

        var failed = DangSubmitting();
        var o = ShipmentFailureMapper.Map(R(false, false, null, null, null, null, CarrierFailureKind.Business));
        failed.ApplyCreateFailed(o.FailureCode!, null);
        Assert.Equal(ShipmentEtoFactory.AggregateVersion(failed), ShipmentEtoFactory.Failed(failed, o, null).AggregateVersion);

        var huy = NewDraft();
        huy.ApplyCancel(ShipmentStatus.Draft);
        Assert.Equal(ShipmentEtoFactory.AggregateVersion(huy), ShipmentEtoFactory.Cancelled(huy, AttemptHuy(huy, Moc), null).AggregateVersion);
    }

    // ═════════════════════════ TC-76 — reflection 3 ETO ═════════════════════════

    private const string Sh = "ShpShipments";
    private const string At = "ShpShipmentCreateAttempts";

    private static readonly (string Prop, string[]? Cot)[] CotChung =
    {
        ("TenantId", new[] { $"{Sh}.TenantId" }),
        ("ShipmentId", new[] { $"{Sh}.Id" }),
        ("OrderId", new[] { $"{Sh}.OrderId" }),
        ("ProviderCode", new[] { $"{Sh}.ProviderCode" }),
        ("AggregateVersion", new[] { $"{Sh}.SubmitAttemptCount", $"{Sh}.Status" }),
        ("CorrelationId", new[] { $"{At}.CorrelationId" }),
    };

    private static readonly (string Prop, string[]? Cot)[] CotThongTinDon =
    {
        ("OrderNumber", new[] { $"{Sh}.OrderNumber" }),
        ("ChannelCode", new[] { $"{Sh}.ChannelCode" }),
        ("ClientOrderCode", new[] { $"{Sh}.ClientOrderCode" }),
        ("CodAmount", new[] { $"{Sh}.CodAmount" }),
        ("CodCurrency", new[] { $"{Sh}.CodCurrency" }),
        ("TotalWeightGrams", new[] { $"{Sh}.TotalWeightGrams" }),
    };

    /// <summary>Bảng ánh xạ <c>thuộc tính → bảng.cột</c> TƯỜNG MINH (SRS §7.1). <c>null</c> = KHÔNG có cột nguồn (ngoại lệ có tên duy nhất).</summary>
    private static Dictionary<Type, (string Prop, string[]? Cot)[]> BangAnhXa() => new()
    {
        [typeof(ShipmentCreatedEto)] = CotChung.Concat(CotThongTinDon).Concat(new (string, string[]?)[]
        {
            ("ProviderTrackingCode", new[] { $"{Sh}.ProviderTrackingCode" }),
            ("ShippingFee", new[] { $"{Sh}.ShippingFee" }),
            ("ShippingFeeCurrency", new[] { $"{Sh}.ShippingFeeCurrency" }),
            ("SlaDueAtUtc", new[] { $"{Sh}.SlaDueAtUtc" }),
        }).ToArray(),
        [typeof(ShipmentCreationFailedEto)] = CotChung.Concat(CotThongTinDon).Concat(new (string, string[]?)[]
        {
            ("FailureCode", new[] { $"{Sh}.FailureCode" }),
            ("FailureKind", null), // NGOẠI LỆ DUY NHẤT có tên (D-515 (2)(i), D-522 (3)(iii))
            ("AttemptCount", new[] { $"{Sh}.SubmitAttemptCount" }),
        }).ToArray(),
        [typeof(ShipmentCancelledEto)] = CotChung.Concat(new (string, string[]?)[]
        {
            ("CancelledAtUtc", new[] { $"{At}.OccurredAtUtc" }),
        }).ToArray(),
    };

    private static readonly Type[] BaEto = { typeof(ShipmentCreatedEto), typeof(ShipmentCreationFailedEto), typeof(ShipmentCancelledEto) };

    [Fact]
    public void TC76_ba_ETO_la_THONG_BAO_INotificationEvent()
    {
        foreach (var t in BaEto)
            Assert.True(typeof(INotificationEvent).IsAssignableFrom(t), $"{t.Name} phải là INotificationEvent (D-515 (2)).");
    }

    [Fact]
    public void TC76_moi_thuoc_tinh_ETO_co_cot_nguon_tru_DUNG_MOT_ngoai_le_ShipmentCreationFailedEto_FailureKind()
    {
        var bang = BangAnhXa();
        var ngoaiLe = new List<string>();

        foreach (var t in BaEto)
        {
            var thucTe = t.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => p.Name).OrderBy(x => x, StringComparer.Ordinal).ToList();
            var khaiBao = bang[t].Select(x => x.Prop).OrderBy(x => x, StringComparer.Ordinal).ToList();
            Assert.NotEmpty(thucTe); // điểm đo
            Assert.Equal(khaiBao, thucTe); // hai chiều: thêm thuộc tính mới chưa khai cột ⇒ đỏ; bảng thừa mục ⇒ đỏ

            foreach (var (prop, cot) in bang[t])
            {
                if (cot is null)
                {
                    ngoaiLe.Add($"{t.Name}.{prop}");
                    continue;
                }

                foreach (var c in cot)
                {
                    var phan = c.Split('.');
                    var kieuThucThe = phan[0] == Sh ? typeof(Shipment) : typeof(ShipmentCreateAttempt);
                    Assert.True(
                        kieuThucThe.GetProperty(phan[1], BindingFlags.Public | BindingFlags.Instance) is not null,
                        $"{t.Name}.{prop} ánh xạ tới cột {c} nhưng {kieuThucThe.Name} không có thuộc tính {phan[1]}.");
                }
            }
        }

        Assert.Equal(new[] { "ShipmentCreationFailedEto.FailureKind" }, ngoaiLe);
    }

    [Fact]
    public void TC76_ShipmentCancelledEto_KHONG_co_Reason_D522_3_i()
    {
        Assert.Null(typeof(ShipmentCancelledEto).GetProperty("Reason"));
        Assert.NotNull(typeof(ShipmentCancelledEto).GetProperty(nameof(ShipmentCancelledEto.CancelledAtUtc))); // điểm đo có tồn tại
    }

    // ═════════════════════════ TC-79 (phần reflection) — GetShipmentsInput ═════════════════════════

    [Fact]
    public void TC79a_GetShipmentsInput_KHONG_cai_ISortedResultRequest_va_0_thuoc_tinh_Sorting()
    {
        Assert.False(typeof(ISortedResultRequest).IsAssignableFrom(typeof(GetShipmentsInput)));
        Assert.Null(typeof(GetShipmentsInput).GetProperty("Sorting"));
        Assert.True(typeof(IPagedResultRequest).IsAssignableFrom(typeof(GetShipmentsInput))); // vẫn phân trang
    }

    // ═════════════════════════ TC02b — permission 20 ↔ 20 (8 của SHP-001 + 7 của SHP-002 `W21-2e` + 5 `Cod.*` của SHP-003 `W28-2b1`) ═════════════════════════

    private static List<string> HangPermissionShipping()
        => typeof(eCommerceConsts.Permissions.Shipping)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!)
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToList();

    private static IEnumerable<PermissionDefinition> LayCaCay(PermissionDefinition p)
        => new[] { p }.Concat(p.Children.SelectMany(LayCaCay));

    [Fact]
    public void TC02b_20_hang_permission_Shipping_khop_hai_chieu_voi_20_AddPermission_cua_provider__8_SHP001_cong_7_SHP002_cong_5_SHP003_W28_2b1()
    {
        var hang = HangPermissionShipping();
        Assert.Equal(20, hang.Count);
        Assert.All(hang, h => Assert.StartsWith("eCommerce.Shipping.", h, StringComparison.Ordinal));

        var ctx = new PermissionDefinitionContext(new ServiceCollection().BuildServiceProvider());
        new eCommercePermissionDefinitionProvider().Define(ctx);
        var dinhNghia = ctx.Groups.Values.SelectMany(g => g.Permissions).SelectMany(LayCaCay)
            .Select(p => p.Name).Where(n => n.StartsWith("eCommerce.Shipping.", StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToList();

        Assert.Equal(hang, dinhNghia); // hằng ⊆ định nghĩa VÀ định nghĩa ⊆ hằng

        // 7 quyền LÁ mới của SHP-002 `W21-2e` (SRS §9) có mặt ĐÍCH DANH ở cả hai nơi — đếm tổng không tự chứng minh đúng 7 tên này.
        var bayMoi = new[]
        {
            eCommerceConsts.Permissions.Shipping.ShipmentsReconcile,
            eCommerceConsts.Permissions.Shipping.ShipmentsOverride,
            eCommerceConsts.Permissions.Shipping.DiscrepanciesView,
            eCommerceConsts.Permissions.Shipping.DiscrepanciesResolve,
            eCommerceConsts.Permissions.Shipping.StatusMappingsView,
            eCommerceConsts.Permissions.Shipping.StatusMappingsManage,
            eCommerceConsts.Permissions.Shipping.StatusMappingsApprove,
        };
        Assert.Equal(7, bayMoi.Distinct(StringComparer.Ordinal).Count());
        Assert.All(bayMoi, q => Assert.Contains(q, hang));
        Assert.All(bayMoi, q => Assert.Contains(q, dinhNghia));
        Assert.Equal(
            new[]
            {
                "eCommerce.Shipping.Discrepancies.Resolve", "eCommerce.Shipping.Discrepancies.View", "eCommerce.Shipping.Shipments.Override", "eCommerce.Shipping.Shipments.Reconcile",
                "eCommerce.Shipping.StatusMappings.Approve", "eCommerce.Shipping.StatusMappings.Manage", "eCommerce.Shipping.StatusMappings.View",
            },
            bayMoi.OrderBy(x => x, StringComparer.Ordinal).ToArray()); // tên đúng SRS §9 — đổi chữ ⇒ đỏ

        // 5 quyền COD của SHP-003 (SRS §9) — tập ĐÍCH DANH, không thừa không thiếu.
        var cod = new[]
        {
            eCommerceConsts.Permissions.Shipping.CodView,
            eCommerceConsts.Permissions.Shipping.CodAdjust,
            eCommerceConsts.Permissions.Shipping.CodApprove,
            eCommerceConsts.Permissions.Shipping.CodReconcile,
            eCommerceConsts.Permissions.Shipping.CodCloseUnknown,
        };
        Assert.Equal(
            new[]
            {
                "eCommerce.Shipping.Cod.View", "eCommerce.Shipping.Cod.Adjust", "eCommerce.Shipping.Cod.Approve", "eCommerce.Shipping.Cod.Reconcile", "eCommerce.Shipping.Cod.CloseUnknown",
            },
            cod);
        Assert.Equal(
            cod.OrderBy(x => x, StringComparer.Ordinal),
            dinhNghia.Where(n => n.StartsWith("eCommerce.Shipping.Cod.", StringComparison.Ordinal)));
    }

    // ═════════════════════════ TC-08 (phần quét app service) ═════════════════════════

    private static readonly Type AppSvc = typeof(ShipmentAppService);

    private static MethodInfo M(string ten) => AppSvc.GetMethod(ten, BindingFlags.Public | BindingFlags.Instance)!;

    [Fact]
    public void TC08_a_ShipmentAppService_Authorize_CAP_CLASS_khong_AllowAnonymous_RemoteService_tat()
    {
        var auth = AppSvc.GetCustomAttribute<AuthorizeAttribute>(inherit: false);
        Assert.NotNull(auth);
        Assert.Null(auth!.Policy); // [Authorize] trần ở class: mọi method tối thiểu phải đăng nhập

        Assert.Null(AppSvc.GetCustomAttribute<AllowAnonymousAttribute>(inherit: true));
        var methods = AppSvc.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Assert.NotEmpty(methods); // điểm đo
        Assert.All(methods, m => Assert.Null(m.GetCustomAttribute<AllowAnonymousAttribute>(inherit: true)));

        var rs = AppSvc.GetCustomAttribute<Volo.Abp.RemoteServiceAttribute>(inherit: false);
        Assert.NotNull(rs);
        Assert.False(rs!.IsEnabled);

        Assert.Null(AppSvc.GetCustomAttribute<UnitOfWorkAttribute>(inherit: false)); // KHÔNG đặt [UnitOfWork] ở cấp class (D-116)
    }

    [Theory]
    [InlineData("CreateShipmentAsync")]
    [InlineData("CancelShipmentAsync")]
    public void TC08_b_Create_va_Cancel_co_UnitOfWork_isTransactional_false_THEO_METHOD(string ten)
    {
        var uow = M(ten).GetCustomAttribute<UnitOfWorkAttribute>(inherit: false);
        Assert.NotNull(uow);
        Assert.False(uow!.IsTransactional); // false (không phải null/true)
        Assert.True(uow.IsTransactional.HasValue);
        Assert.False(uow.IsDisabled);
    }

    [Theory]
    [InlineData("GetAsync")]
    [InlineData("GetListAsync")]
    [InlineData("GetCreateAttemptsAsync")]
    public void TC08_b_method_doc_KHONG_gan_UnitOfWork_isTransactional_false(string ten)
    {
        var uow = M(ten).GetCustomAttribute<UnitOfWorkAttribute>(inherit: false);
        Assert.Null(uow);
    }

    [Fact]
    public void TC08_c_moi_UnitOfWorkManager_Begin_trong_ShipmentAppService_deu_requiresNew_true()
    {
        var tep = Path.Combine(GocRepo(), "modules", "ShippingHub", "eCommerce.ShippingHub.Application", "Shipments", "ShipmentAppService.cs");
        var dong = File.ReadAllLines(tep).Where(l => !l.TrimStart().StartsWith("//", StringComparison.Ordinal)).Where(l => l.Contains("UnitOfWorkManager.Begin(", StringComparison.Ordinal)).ToList();
        Assert.True(dong.Count >= 5, $"quét rỗng: chỉ thấy {dong.Count} lời gọi Begin");
        Assert.All(dong, l => Assert.Contains("requiresNew: true", l, StringComparison.Ordinal));
    }

    [Fact]
    public void TC08_d_mapping_method_permission_Create_Cancel_View_dung_theo_SRS_9()
    {
        string? P(string ten) => M(ten).GetCustomAttribute<AuthorizeAttribute>(inherit: false)?.Policy;

        Assert.Equal(eCommerceConsts.Permissions.Shipping.ShipmentsCreate, P("CreateShipmentAsync"));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.ShipmentsCancel, P("CancelShipmentAsync"));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.ShipmentsView, P("GetAsync"));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.ShipmentsView, P("GetListAsync"));
        Assert.Equal(eCommerceConsts.Permissions.Shipping.ShipmentsView, P("GetCreateAttemptsAsync"));
    }

    [Fact]
    public void TC08_e_moi_method_cua_IShipmentAppService_deu_co_Authorize_theo_method_o_ban_cai_dat()
    {
        var thuc = AppSvc.GetInterfaces().Single(i => i.Name == "IShipmentAppService");
        var ten = thuc.GetMethods().Select(m => m.Name).ToList();
        Assert.True(ten.Count >= 5);
        foreach (var t in ten)
            Assert.False(string.IsNullOrEmpty(M(t).GetCustomAttribute<AuthorizeAttribute>(inherit: false)?.Policy), $"{t} thiếu [Authorize(<permission>)] theo method.");
    }

    // ═════════════════════════ D-511 / D-523 — quét mã nguồn ═════════════════════════

    [Fact]
    public void D511_toan_module_ShipmentAttemptResult_Rejected_chi_o_ShipmentAttempts_va_ShipmentFailureMapper__sau_khi_co_ShipmentAppService()
    {
        var vp = MaNguonModule()
            .Where(x => Regex.IsMatch(x.Dong, @"\bShipmentAttemptResult\s*\.\s*Rejected\b", RegexOptions.CultureInvariant))
            .Where(x => x.Tep is not ("ShipmentAttempts.cs" or "ShipmentFailureMapper.cs"))
            .Select(x => $"{x.Tep}: {x.Dong.Trim()}")
            .ToList();
        Assert.True(vp.Count == 0, "Rejected lọt ra ngoài chỗ duy nhất:\n  " + string.Join("\n  ", vp));
        Assert.Contains(MaNguonModule(), x => x.Tep == "ShipmentAppService.cs"); // điểm đo: app service đã nằm trong phạm vi quét
    }

    [Fact]
    public void D523_0_ma_nguon_nhac_ShipmentCreateLockTtlSeconds_khong_co_co_che_TTL_khoa()
    {
        var vp = MaNguonModule().Where(x => x.Dong.Contains("ShipmentCreateLockTtlSeconds", StringComparison.Ordinal)).Select(x => x.Tep).Distinct().ToList();
        Assert.True(vp.Count == 0, "ShipmentCreateLockTtlSeconds có trong mã: " + string.Join(", ", vp));
    }
}
