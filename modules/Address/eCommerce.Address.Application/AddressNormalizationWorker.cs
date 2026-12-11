using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;

namespace eCommerce.Address;

/// <summary>
/// **Worker định kỳ của `ADDR-003`**: lưới quét soát lại (`D-457`) rồi job chuẩn hoá lô A4. Mỗi job tự đọc cờ
/// bật/tắt và tự khoá theo tenant.
/// </summary>
public class AddressNormalizationWorker : AsyncPeriodicBackgroundWorkerBase
{
    public AddressNormalizationWorker(
        AbpAsyncTimer timer,
        IServiceScopeFactory serviceScopeFactory,
        IOptions<AddressNormalizationOptions> tuyChon)
        : base(timer, serviceScopeFactory)
    {
        var phut = tuyChon.Value.JobPeriodMinutes <= 0
            ? AddressNormalizationOptions.NhipMacDinhPhut
            : tuyChon.Value.JobPeriodMinutes;
        Timer.Period = phut * 60 * 1000;
        Timer.RunOnStart = true;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        // Log vô điều kiện: phân biệt "job không chạy" với "chạy mà không có việc".
        Logger.LogInformation("JOB address-normalization: bắt đầu một lượt.");

        using var scope = workerContext.ServiceProvider.CreateScope();

        var soSoatLai = await scope.ServiceProvider.GetRequiredService<AddressRenormalizeJob>().QuetTatCaAsync();
        var soTrongLo = await scope.ServiceProvider.GetRequiredService<AddressBatchNormalizeJob>().ChayAsync();

        Logger.LogInformation(
            "JOB address-normalization: xong — {SoSoatLai} dòng soát lại, {SoTrongLo} địa chỉ chuẩn hoá lô.",
            soSoatLai, soTrongLo);
    }
}
