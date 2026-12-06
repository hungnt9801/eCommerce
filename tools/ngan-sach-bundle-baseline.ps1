# ngan-sach-bundle-baseline.ps1 -- DU LIEU DONG BANG cho cong ngan sach bundle (`D-361`, WP-45/U45-4).
#
# TEP NAY DUOC DOT-SOURCE (khong chay truc tiep):
#     . (Join-Path $PSScriptRoot 'ngan-sach-bundle-baseline.ps1')
#
# VI SAO LA `.ps1` CHU KHONG PHAI `.json`: vung ghi cua vai `ops` la `tools/*.ps1`
# (`.claude/scopes.json`); mot tep `.json` trong `tools/` se bi hook chan.
#
# LUAT SUA (`D-361` (1)):
#   * Chi vai `ops` sua tep nay.
#   * HA/XOA `NganSachByte` hoac XOA mot muc `DangKy` = TU DO (chi siet tu do, noi phai co D-xx).
#   * NANG `NganSachByte` / THEM `DangKy` = PHAI co dong `D-xx` (va ghi ly do vao `LyDo`).
#
# SO DO: tong byte gzip MUC 9 cua moi tep `.js` thuoc "First Load JS" cua route, doc tu
# `.next/app-build-manifest.json` + `.next/build-manifest.json` (`D-361` (4)).
# `NguongByte` = 200 x 1024 (200 KiB) theo `docs/ui/01-kien-truc-ui.md` §8.
# Sinh boi `tools/kiem-ngan-sach-bundle.ps1 -GhiBaseline`; KHONG sua bang tay tru khi co D-xx.

$NganSachBundle = @{
    NguongByte = 204800
    NgayDo     = '2026-12-01'
    NenTang    = 'win-dev'
    DanhSach   = @(
        'product/item'
        'inventory/bill'
        'order/manage'
        'customer/list'
        'pos/bill/list'
        'promotion'
        'notifications/queue'
        'notifications/batches'
        'notifications/templates'
    )
    DangKy     = @{
        'order/manage' = @{ NganSachByte = 267264; LyDo = 'D-361'; Chu = 'WP-47' }
        'customer/list' = @{ NganSachByte = 267264; LyDo = 'D-361'; Chu = 'WP-47' }
        'pos/bill/list' = @{ NganSachByte = 269312; LyDo = 'D-361'; Chu = 'WP-47' }
        'promotion' = @{ NganSachByte = 267264; LyDo = 'D-361'; Chu = 'WP-47' }
        'notifications/queue' = @{ NganSachByte = 272384; LyDo = 'D-361'; Chu = 'WP-47' }
    }

}