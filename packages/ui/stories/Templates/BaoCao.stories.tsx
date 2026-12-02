import { useState, type CSSProperties } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import {
  Alert,
  Button,
  Card,
  CardHeader,
  CardTitle,
  Chart,
  Checkbox,
  DataTable,
  DateRange,
  ErrorState,
  ExportButton,
  PageHeader,
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
  StatCard,
  amount,
  int,
  money,
  type ChartLabels,
  type ChartRow,
  type ChartSeries,
  type DataTableColumn,
  type DataTableLabels,
  type DateRangeLabels,
  type DateRangeValue,
  type ExportButtonColumn,
  type ExportButtonLabels,
  type PageHeaderLabels,
  type StatCardLabels,
} from "../../src/index";

/**
 * **Template `Templates/BaoCao`** (BR-21/BR-24, §3.6). Ghép `PageHeader` →
 * form lọc tĩnh (`DateRange` + nguồn + `theoThang`, **không** submit API) →
 * 4 `StatCard` (`size="md"`) → `Chart` (bar xếp chồng) → `DataTable` →
 * `ExportButton` (CSV BOM `;`).
 *
 * - Dữ liệu giả **tất định**, **0** gọi API/`fetch`; chuỗi hiển thị ở story/labels.
 * - Route thật giữ `?tu,den,nguon,theoThang`; story dùng `DateRange` (chỉ mẫu
 *   trang — §6.8) và vẫn mang tên tham số `tu`/`den` qua input ẩn.
 * - `Empty` = `Alert tone="info"` "chưa tổng hợp" + bảng rỗng, **không** phải
 *   lỗi; `Error` = `ErrorState` + "Thử lại"; `Loading` = skeleton từng pattern.
 * - Sáng/tối/compact đổi bằng toolbar Storybook (`data-theme`/`data-density`).
 */

const BUSINESS = "demo";

const pageStyle: CSSProperties = {
  display: "grid",
  gap: "var(--space-4)",
  padding: "var(--space-6)",
};

const kpiGridStyle: CSSProperties = {
  display: "grid",
  gridTemplateColumns: "repeat(4, minmax(0, 1fr))",
  gap: "var(--space-3)",
};

const filterGridStyle: CSSProperties = {
  display: "flex",
  flexWrap: "wrap",
  alignItems: "flex-end",
  gap: "var(--space-3)",
  margin: 0,
};

const fieldStyle: CSSProperties = {
  display: "grid",
  gap: "var(--space-1)",
};

const fieldLabelStyle: CSSProperties = {
  fontSize: "var(--font-size-xs)",
  color: "var(--text-muted-strong)",
};

const checkRowStyle: CSSProperties = {
  display: "inline-flex",
  alignItems: "center",
  gap: "var(--space-1)",
  fontSize: "var(--font-size-sm)",
  color: "var(--text)",
  minHeight: "var(--control-h)",
};

const snapshotStyle: CSSProperties = {
  margin: 0,
  marginLeft: "auto",
  fontSize: "var(--font-size-sm)",
  color: "var(--text-muted-strong)",
};

const definitionStyle: CSSProperties = {
  margin: 0,
  fontSize: "var(--font-size-sm)",
  color: "var(--text-muted-strong)",
};

const headerLabels: PageHeaderLabels = {
  breadcrumb: "Đường dẫn trang",
  back: "Quay lại",
};

const statLabels: StatCardLabels = {
  comparePeriod: "so với kỳ trước",
  up: "tăng",
  down: "giảm",
  flat: "không đổi",
  sparklineAlt: (days) => `Xu hướng ${days} ngày`,
  error: "Không tải được số liệu",
};

const chartLabels: ChartLabels = {
  imgAlt: "Biểu đồ doanh thu theo ngày",
  showTable: "Xem bảng số liệu",
  tableCaption: "Số liệu doanh thu theo ngày",
  columnLabel: "Ngày",
  columnTotal: "Tổng",
  empty: "Chưa có dữ liệu để vẽ biểu đồ.",
  loading: "Đang tải biểu đồ…",
};

const dateRangeLabels: DateRangeLabels = {
  placeholder: "Chọn khoảng ngày",
  clear: "Xoá khoảng ngày",
  invalidRange: "Ngày kết thúc phải sau hoặc bằng ngày bắt đầu",
  from: "Từ",
  to: "Đến",
  ariaLabel: "Khoảng ngày",
  prevMonth: "Tháng trước",
  nextMonth: "Tháng sau",
};

const tableLabels: DataTableLabels = {
  caption: "Bảng doanh thu theo kỳ",
  loading: "Đang tải bảng doanh thu…",
  empty: "Chưa tổng hợp — chưa có số liệu để hiện.",
  emptyFiltered: "Kỳ này không có chứng từ nào.",
  error: "Không tải được bảng doanh thu",
  retry: "Thử lại",
  selectRow: (name) => `Chọn dòng ${name}`,
  selectAllPage: "Chọn tất cả trang",
  selectAllMatching: (total) => `Chọn tất cả ${total} kết quả`,
  clearSelection: "Bỏ chọn",
  sortAsc: (column) => `Sắp xếp tăng theo ${column}`,
  sortDesc: (column) => `Sắp xếp giảm theo ${column}`,
  sortNone: (column) => `Bỏ sắp xếp theo ${column}`,
  groupCount: (count) => `${count} dòng`,
  totalRow: "Tổng",
  clearFilters: "Xoá lọc",
};

const exportLabels: ExportButtonLabels = {
  export: "Xuất CSV",
  exporting: "Đang xuất…",
  empty: "Không có dữ liệu để xuất",
  scopeHint: (count) => `Chỉ xuất ${count} dòng đang tải`,
  error: "Không xuất được tệp",
};

const series: ChartSeries[] = [
  { key: "banLe", name: "Bán lẻ", tone: "primary" },
  { key: "donHang", name: "Đơn hàng", tone: "secondary" },
];

const chartData: ChartRow[] = [
  { label: "26/11", values: { banLe: 9200000, donHang: 5800000 } },
  { label: "27/11", values: { banLe: 10400000, donHang: 6100000 } },
  { label: "28/11", values: { banLe: 8900000, donHang: 5200000 } },
  { label: "29/11", values: { banLe: 12100000, donHang: 7400000 } },
  { label: "30/11", values: { banLe: 11700000, donHang: 6900000 } },
  { label: "01/12", values: { banLe: 10800000, donHang: 6400000 } },
  { label: "02/12", values: { banLe: 12480000, donHang: 8060000 } },
];

const chartSummary =
  "Doanh thu 7 ngày gần nhất đạt 121.440.000 ₫ (bán lẻ 75.580.000 ₫, đơn hàng 45.860.000 ₫).";

const emptyChartSummary = "Chưa có số liệu doanh thu cho kỳ này.";

interface RevenueRow {
  period: string;
  retail: number;
  orders: number;
  total: number;
  vat: number;
  documents: number;
}

const rows: RevenueRow[] = [
  {
    period: "27/11/2026",
    retail: 10400000,
    orders: 6100000,
    total: 16500000,
    vat: 1500000,
    documents: 38,
  },
  {
    period: "28/11/2026",
    retail: 8900000,
    orders: 5200000,
    total: 14100000,
    vat: 1282000,
    documents: 31,
  },
  {
    period: "29/11/2026",
    retail: 12100000,
    orders: 7400000,
    total: 19500000,
    vat: 1773000,
    documents: 47,
  },
  {
    period: "30/11/2026",
    retail: 11700000,
    orders: 6900000,
    total: 18600000,
    vat: 1691000,
    documents: 44,
  },
  {
    period: "01/12/2026",
    retail: 10800000,
    orders: 6400000,
    total: 17200000,
    vat: 1564000,
    documents: 40,
  },
  {
    period: "02/12/2026",
    retail: 12480000,
    orders: 8060000,
    total: 20540000,
    vat: 1867000,
    documents: 58,
  },
];

const columns: DataTableColumn<RevenueRow>[] = [
  {
    key: "period",
    header: "Kỳ",
    cell: (row) => row.period,
    rowHeader: true,
    width: 140,
  },
  {
    key: "retail",
    header: "Bán lẻ",
    cell: (row) => amount(row.retail),
    numeric: true,
  },
  {
    key: "orders",
    header: "Đơn hàng",
    cell: (row) => amount(row.orders),
    numeric: true,
  },
  {
    key: "total",
    header: "Tổng doanh thu",
    cell: (row) => amount(row.total),
    numeric: true,
  },
  { key: "vat", header: "VAT", cell: (row) => amount(row.vat), numeric: true },
  {
    key: "documents",
    header: "Số chứng từ",
    cell: (row) => int(row.documents),
    numeric: true,
  },
];

const exportColumns: ExportButtonColumn<RevenueRow>[] = [
  { key: "period", label: "Kỳ", csvValue: (row) => row.period },
  { key: "retail", label: "Bán lẻ", csvValue: (row) => String(row.retail) },
  { key: "orders", label: "Đơn hàng", csvValue: (row) => String(row.orders) },
  {
    key: "total",
    label: "Tổng doanh thu",
    csvValue: (row) => String(row.total),
  },
  { key: "vat", label: "VAT", csvValue: (row) => String(row.vat) },
  {
    key: "documents",
    label: "Số chứng từ",
    csvValue: (row) => String(row.documents),
  },
];

interface KpiSpec {
  key: string;
  label: string;
  value: string;
  unit?: string;
}

const DEFAULT_KPIS: KpiSpec[] = [
  { key: "total", label: "Tổng doanh thu", value: money(486200000), unit: "₫" },
  { key: "retail", label: "Bán lẻ (POS)", value: money(298400000), unit: "₫" },
  { key: "orders", label: "Đơn hàng", value: money(187800000), unit: "₫" },
  { key: "documents", label: "Số chứng từ", value: int(1284) },
];

const defaultRange: DateRangeValue = {
  from: new Date(2026, 11, 1),
  to: new Date(2026, 11, 30),
};

function toIsoDate(date: Date | null): string {
  if (!date) return "";
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");
  return `${date.getFullYear()}-${month}-${day}`;
}

export type BaoCaoState = "default" | "loading" | "empty" | "error";

interface FilterFormProps {
  value: DateRangeValue;
  onChange: (value: DateRangeValue) => void;
  disabled?: boolean;
}

function FilterForm({ value, onChange, disabled = false }: FilterFormProps) {
  return (
    <Card>
      <form
        style={filterGridStyle}
        onSubmit={(event) => {
          event.preventDefault();
        }}
      >
        <div style={fieldStyle}>
          <span id="baocao-range-label" style={fieldLabelStyle}>
            Khoảng ngày
          </span>
          <DateRange
            aria-labelledby="baocao-range-label"
            value={value}
            onChange={onChange}
            labels={dateRangeLabels}
            disabled={disabled}
            presets={[
              { label: "7 ngày qua", days: 7 },
              { label: "30 ngày qua", days: 30 },
            ]}
          />
          <input type="hidden" name="tu" value={toIsoDate(value.from)} />
          <input type="hidden" name="den" value={toIsoDate(value.to)} />
        </div>

        <div style={fieldStyle}>
          <span id="baocao-source-label" style={fieldLabelStyle}>
            Nguồn
          </span>
          <Select name="nguon" defaultValue="both">
            <SelectTrigger
              aria-labelledby="baocao-source-label"
              style={{ minWidth: 180 }}
            >
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              <SelectItem value="both">Cả hai</SelectItem>
              <SelectItem value="pos">Bán lẻ</SelectItem>
              <SelectItem value="order">Đơn hàng</SelectItem>
            </SelectContent>
          </Select>
        </div>

        <div style={fieldStyle}>
          <span style={fieldLabelStyle}>Tuỳ chọn</span>
          <span style={checkRowStyle}>
            <Checkbox
              name="theoThang"
              value="true"
              defaultChecked
              aria-label="Gom theo tháng"
              disabled={disabled}
            />
            Gom theo tháng
          </span>
        </div>

        <Button type="submit" variant="primary" disabled={disabled}>
          Xem
        </Button>
        <Button
          type="button"
          variant="ghost"
          disabled={disabled}
          onClick={() => onChange(defaultRange)}
        >
          Mặc định 30 ngày
        </Button>

        <p style={snapshotStyle}>
          Mốc đã tổng hợp: <b>02/12/2026</b>
        </p>
      </form>
    </Card>
  );
}

function BaoCaoPage({ state }: { state: BaoCaoState }) {
  const [range, setRange] = useState<DateRangeValue>(defaultRange);

  const loading = state === "loading";
  const empty = state === "empty";
  const error = state === "error";

  const kpis = empty
    ? DEFAULT_KPIS.map((kpi) => ({ ...kpi, value: "—", unit: undefined }))
    : DEFAULT_KPIS;

  return (
    <main style={pageStyle}>
      <PageHeader
        labels={headerLabels}
        title="Doanh thu"
        description="Từ số liệu đã tổng hợp. Hoá đơn đã huỷ và đơn đã huỷ không được tính."
        actions={
          <>
            <ExportButton<RevenueRow>
              columns={exportColumns}
              rows={empty ? [] : rows}
              screenSlug="doanh-thu"
              labels={exportLabels}
              disabled={loading || error}
              onExport={() => {}}
            />
            <Button asChild variant="secondary">
              <a href={`/${BUSINESS}/report/inventory`}>
                Báo cáo tồn kho →
              </a>
            </Button>
          </>
        }
      />

      <FilterForm value={range} onChange={setRange} disabled={loading} />

      {error ? (
        <ErrorState
          title="Không tải được báo cáo doanh thu"
          description="Lời gọi /api/v1/reports/revenue thất bại. Kiểm tra kết nối rồi thử lại."
          onRetry={() => {}}
          retryLabel="Thử lại"
        />
      ) : (
        <>
          {empty ? (
            <Alert tone="info" title="Chưa tổng hợp cho kỳ này">
              Đây <b>không phải</b> &quot;0 đồng&quot;: job tổng hợp chạy mỗi 15
              phút. Chọn khoảng ngày khác hoặc chờ lượt tổng hợp kế tiếp.
            </Alert>
          ) : null}

          <section aria-label="Chỉ số doanh thu" style={kpiGridStyle}>
            {kpis.map((kpi) => (
              <StatCard
                key={kpi.key}
                size="md"
                label={kpi.label}
                value={kpi.value}
                unit={kpi.unit}
                loading={loading}
                labels={statLabels}
              />
            ))}
          </section>

          <Card>
            <CardHeader>
              <CardTitle as="h2">Biểu đồ doanh thu</CardTitle>
            </CardHeader>
            <Chart
              id="baocao-revenue"
              kind="bar"
              data={empty ? [] : chartData}
              series={series}
              summary={empty ? emptyChartSummary : chartSummary}
              labels={chartLabels}
              loading={loading}
              formatValue={(value) => `${money(value)} ₫`}
            />
          </Card>

          <DataTable<RevenueRow>
            rows={empty ? [] : rows}
            columns={columns}
            rowKey={(row) => row.period}
            labels={tableLabels}
            loading={loading}
          />

          <p style={definitionStyle}>
            Doanh thu = Σ thành tiền dòng (chưa VAT) − chiết khấu chứng từ. Ngày
            kinh doanh tính theo giờ Việt Nam (UTC+7).
          </p>
        </>
      )}
    </main>
  );
}

const meta = {
  title: "Templates/BaoCao",
  parameters: { layout: "fullscreen" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  name: "Default",
  render: () => <BaoCaoPage state="default" />,
};

export const Loading: Story = {
  name: "Loading",
  render: () => <BaoCaoPage state="loading" />,
};

export const Empty: Story = {
  name: "Empty",
  render: () => <BaoCaoPage state="empty" />,
};

export const Error: Story = {
  name: "Error",
  render: () => <BaoCaoPage state="error" />,
};
