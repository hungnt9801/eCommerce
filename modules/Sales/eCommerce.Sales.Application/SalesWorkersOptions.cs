namespace eCommerce.Application.Sales;

/// <summary>
/// Cờ vận hành các job của Sales (`SAL-006-arch` §4), section <see cref="Section"/>, **mặc định tắt**: tắt thì không đăng ký worker nào
/// và ghi một log `Warning` lúc khởi động. `OrderDerivedStatusScanWorker` không nằm sau cờ này. Phải bật trước khi bật
/// `Returns.GatewayRefundEnabled`, nếu không phiếu chưa rõ kết quả hoàn sẽ treo mãi.
/// </summary>
public class SalesWorkersOptions
{
    public const string Section = "Sales:Workers";

    public bool Enabled { get; set; }
}
