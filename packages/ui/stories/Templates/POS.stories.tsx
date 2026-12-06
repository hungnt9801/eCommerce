import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import {
  Alert,
  Button,
  Card,
  CardHeader,
  CardTitle,
  EditableGrid,
  FormField,
  Input,
  Kbd,
  Label,
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
  Tabs,
  TabsContent,
  TabsList,
  TabsTrigger,
  ToggleGroup,
  ToggleGroupItem,
  money,
  type EditableGridColumn,
  type EditableGridLabels,
} from "../../src/index";

/**
 * **Template `Templates/POS`** (UI-50 §6.1, `D-390`). Ghép tab hoá đơn
 * (`Tabs`) → tìm/quét (`Input` + `ToggleGroup` 3 chế độ + `Kbd`) → giỏ
 * (`EditableGrid`, không cột STT, `data-pos-dong` trên `<tr>`) → rail thanh
 * toán (`Card` + `Select` + 2 `Button` primary/secondary + `Kbd`).
 *
 * - Dữ liệu giả **tất định**, **0** `fetch`/`indexedDB`, **0** `next-intl`;
 *   mọi chuỗi hiển thị nằm ở `labels`/hằng trong story (`D-353`).
 * - Bố cục §3.2: `minmax(0,1fr) 340px`, rail sticky, vùng giỏ cuộn trong;
 *   `narrow` đổi thành 1 cột (DOM main trước rail).
 * - Bốn trạng thái: `default` · `loading` (skeleton giỏ + nút loading) ·
 *   `empty` (giỏ rỗng **không** phải lỗi) · `error` (`Alert` + thử lại).
 * - Sáng/tối/compact đổi bằng toolbar Storybook (`data-theme`/`data-density`).
 */

export type PosTemplateState = "default" | "loading" | "empty" | "error";
export type PosTemplateMode = "scan" | "search" | "quantity";

export interface PosInvoice {
  key: string;
  /** Invoice number only; `labels.tabItem` builds the visible tab label. */
  number: string;
}

export interface PosCartRow {
  sku: string;
  name: string;
  quantity: string;
  unitPrice: string;
  discountAmount: string;
  /** Precomputed by the caller — the template never calculates business totals. */
  amount?: string;
}

export interface PosTemplateLabels {
  title: string;
  counter: string;
  sessionLine: string;
  tabsLabel: string;
  tabItem: (number: string) => string;
  tabNew: string;
  searchLabel: string;
  searchPlaceholder: string;
  searchMode: string;
  modeScan: string;
  modeSearch: string;
  modeQuantity: string;
  cartEmpty: string;
  cartProduct: string;
  cartQuantity: string;
  cartUnitPrice: string;
  cartLineDiscount: string;
  cartAmount: string;
  shortcutHint: ReactNode;
  customerTitle: string;
  customerLabel: string;
  customerPlaceholder: string;
  paymentTitle: string;
  paymentMethod: string;
  paymentCash: string;
  paymentTransfer: string;
  paymentCard: string;
  save: string;
  saveAndPrint: string;
  loading: string;
  retry: string;
  errorTitle: string;
  errorDescription: string;
  grid: EditableGridLabels;
}

export interface PosTemplateProps {
  state?: PosTemplateState;
  mode?: PosTemplateMode;
  narrow?: boolean;
  invoices: PosInvoice[];
  activeKey: string;
  rows: PosCartRow[];
  /** Rendered only inside the grid `<tfoot>` (UI-50 §6.1). */
  totals?: Record<string, ReactNode>;
  labels: PosTemplateLabels;
}

const rootStyle: CSSProperties = {
  display: "flex",
  flexDirection: "column",
  gap: "var(--space-3)",
  padding: "var(--space-4)",
  height: "calc(100dvh - 52px - 2 * var(--space-5))",
  minWidth: 0,
};

const headerStyle: CSSProperties = {
  display: "flex",
  alignItems: "flex-start",
  justifyContent: "space-between",
  gap: "var(--space-3)",
};

const titleStyle: CSSProperties = {
  margin: 0,
  fontSize: "var(--font-size-2xl)",
  fontWeight: 600,
  color: "var(--text)",
};

const mutedStyle: CSSProperties = {
  margin: 0,
  fontSize: "var(--font-size-xs)",
  color: "var(--text-muted-strong)",
};

const tabsRootStyle: CSSProperties = {
  display: "flex",
  flexDirection: "column",
  gap: "var(--space-2)",
  minHeight: 0,
  minWidth: 0,
};

const tabsBarStyle: CSSProperties = {
  display: "flex",
  alignItems: "center",
  justifyContent: "space-between",
  gap: "var(--space-2)",
};

const bodyStyle = (narrow: boolean): CSSProperties => ({
  display: "grid",
  gridTemplateColumns: narrow ? "minmax(0,1fr)" : "minmax(0,1fr) 340px",
  gap: "var(--space-3)",
  alignItems: "start",
  minHeight: 0,
  minWidth: 0,
});

const leftStyle: CSSProperties = {
  display: "grid",
  gridTemplateRows: "auto minmax(0,1fr) auto",
  gap: "var(--space-2)",
  minHeight: 0,
  minWidth: 0,
};

const searchRowStyle: CSSProperties = {
  display: "flex",
  alignItems: "flex-end",
  gap: "var(--space-2)",
  flexWrap: "wrap",
};

const cartScrollStyle: CSSProperties = {
  minHeight: 0,
  overflow: "auto",
};

const tabPanelStyle: CSSProperties = {
  display: "grid",
  gap: "var(--space-2)",
};

const shortcutStyle: CSSProperties = {
  display: "flex",
  flexWrap: "wrap",
  alignItems: "center",
  gap: "var(--space-2)",
  margin: 0,
  fontSize: "var(--font-size-xs)",
  color: "var(--text-muted-strong)",
};

const railStyle = (narrow: boolean): CSSProperties => ({
  display: "grid",
  gap: "var(--space-3)",
  position: narrow ? "static" : "sticky",
  top: "var(--space-2)",
});

const cartEmptyStyle: CSSProperties = {
  margin: 0,
  fontSize: "var(--font-size-sm)",
  color: "var(--text-muted-strong)",
};

const productStyle: CSSProperties = {
  display: "flex",
  flexDirection: "column",
  gap: "var(--space-0)",
};

const skuStyle: CSSProperties = {
  fontSize: "var(--font-size-xs)",
  color: "var(--text-muted-strong)",
};

const cardBodyStyle: CSSProperties = {
  display: "grid",
  gap: "var(--space-3)",
};

const actionsStyle: CSSProperties = {
  display: "grid",
  gap: "var(--space-2)",
};

function PosTemplate({
  state = "default",
  mode = "scan",
  narrow = false,
  invoices,
  activeKey,
  rows,
  totals,
  labels,
}: PosTemplateProps) {
  const loading = state === "loading";
  const empty = state === "empty";
  const error = state === "error";
  const effectiveRows = empty ? [] : rows;

  const cartColumns: EditableGridColumn<PosCartRow>[] = [
    {
      key: "name",
      header: labels.cartProduct,
      type: "custom",
      renderCell: (row) => (
        <span style={productStyle}>
          <span>{row.name}</span>
          <span style={skuStyle}>{row.sku}</span>
        </span>
      ),
    },
    {
      key: "quantity",
      header: labels.cartQuantity,
      type: "quantity",
      width: 80,
    },
    {
      key: "unitPrice",
      header: labels.cartUnitPrice,
      type: "money",
      width: 110,
    },
    {
      key: "discountAmount",
      header: labels.cartLineDiscount,
      type: "money",
      width: 90,
    },
    {
      key: "amount",
      header: labels.cartAmount,
      type: "money",
      readOnly: true,
      width: 110,
      formatCell: (value) => (value ? money(Number(value)) : ""),
    },
  ];

  return (
    <main
      style={rootStyle}
      data-pos-template="true"
      data-state={state}
      data-mode={mode}
      data-narrow={narrow ? "true" : "false"}
    >
      <header style={headerStyle}>
        <div>
          <h1 style={titleStyle}>{labels.title}</h1>
          <p style={mutedStyle}>
            {labels.counter} · {labels.sessionLine}
          </p>
        </div>
      </header>

      <Tabs value={activeKey} style={tabsRootStyle}>
        <div style={tabsBarStyle}>
          <TabsList aria-label={labels.tabsLabel}>
            {invoices.map((invoice) => (
              <TabsTrigger key={invoice.key} value={invoice.key}>
                {labels.tabItem(invoice.number)}
              </TabsTrigger>
            ))}
          </TabsList>
          <Button type="button" variant="secondary" size="sm">
            {labels.tabNew} <Kbd>F1</Kbd>
          </Button>
        </div>

        <div style={bodyStyle(narrow)} data-pos-body="true">
          <section style={leftStyle} aria-label={labels.searchLabel}>
            <div style={searchRowStyle}>
              <FormField label={labels.searchLabel}>
                <Input
                  type="search"
                  placeholder={labels.searchPlaceholder}
                  aria-keyshortcuts="F3"
                />
              </FormField>
              <ToggleGroup
                type="single"
                value={mode}
                onValueChange={() => {}}
                aria-label={labels.searchMode}
                size="sm"
              >
                <ToggleGroupItem value="scan">
                  {labels.modeScan}
                </ToggleGroupItem>
                <ToggleGroupItem value="search">
                  {labels.modeSearch}
                </ToggleGroupItem>
                <ToggleGroupItem value="quantity">
                  {labels.modeQuantity}
                </ToggleGroupItem>
              </ToggleGroup>
            </div>

            <div style={cartScrollStyle}>
              {invoices.map((invoice) => (
                <TabsContent
                  key={invoice.key}
                  value={invoice.key}
                  style={tabPanelStyle}
                >
                  {error ? (
                    <Alert
                      tone="danger"
                      title={labels.errorTitle}
                      actions={
                        <Button type="button" variant="secondary" size="sm">
                          {labels.retry}
                        </Button>
                      }
                    >
                      {labels.errorDescription}
                    </Alert>
                  ) : (
                    <>
                      {empty ? (
                        <p style={cartEmptyStyle}>{labels.cartEmpty}</p>
                      ) : null}
                      <EditableGrid<PosCartRow>
                        rows={invoice.key === activeKey ? effectiveRows : []}
                        columns={cartColumns}
                        labels={labels.grid}
                        lineKey={(row) => row.sku}
                        rowLabel={(row) => row.name}
                        showRowNumber={false}
                        enterCreatesRow={false}
                        minRows={0}
                        loading={loading}
                        totals={totals}
                        rowProps={(row) => ({ "data-pos-dong": row.sku })}
                      />
                    </>
                  )}
                </TabsContent>
              ))}
            </div>

            <p style={shortcutStyle}>{labels.shortcutHint}</p>
          </section>

          <aside
            style={railStyle(narrow)}
            data-pos-rail="true"
            aria-label={labels.paymentTitle}
          >
            <Card>
              <CardHeader>
                <CardTitle as="h2">{labels.customerTitle}</CardTitle>
              </CardHeader>
              <div style={cardBodyStyle}>
                <FormField label={labels.customerLabel}>
                  <Input
                    type="search"
                    placeholder={labels.customerPlaceholder}
                    aria-keyshortcuts="F4"
                  />
                </FormField>
              </div>
            </Card>

            <Card>
              <CardHeader>
                <CardTitle as="h2">{labels.paymentTitle}</CardTitle>
              </CardHeader>
              <div style={cardBodyStyle}>
                <div style={{ display: "grid", gap: "var(--space-1)" }}>
                  <Label htmlFor="pos-payment-method">
                    {labels.paymentMethod}
                  </Label>
                  <Select defaultValue="cash">
                    <SelectTrigger
                      id="pos-payment-method"
                      aria-label={labels.paymentMethod}
                    >
                      <SelectValue />
                    </SelectTrigger>
                    <SelectContent>
                      <SelectItem value="cash">
                        {labels.paymentCash}
                      </SelectItem>
                      <SelectItem value="transfer">
                        {labels.paymentTransfer}
                      </SelectItem>
                      <SelectItem value="card">
                        {labels.paymentCard}
                      </SelectItem>
                    </SelectContent>
                  </Select>
                </div>

                <div style={actionsStyle}>
                  <Button
                    type="button"
                    variant="primary"
                    aria-keyshortcuts="F9"
                    loading={loading}
                    labels={{ loading: labels.loading }}
                  >
                    {labels.save} <Kbd>F9</Kbd>
                  </Button>
                  <Button
                    type="button"
                    variant="secondary"
                    aria-keyshortcuts="F10"
                  >
                    {labels.saveAndPrint} <Kbd>F10</Kbd>
                  </Button>
                </div>
              </div>
            </Card>
          </aside>
        </div>
      </Tabs>
    </main>
  );
}

const gridLabels: EditableGridLabels = {
  caption: "Giỏ hàng POS",
  rowNumber: "STT",
  actions: "Thao tác",
  addRow: "Thêm dòng",
  deleteRow: (rowNumber) => `Xoá dòng ${rowNumber}`,
  cell: (columnLabel, rowLabel) => `${columnLabel}, dòng ${rowLabel}`,
  cellInvalid: "Giá trị không hợp lệ",
  totalRow: "Tổng",
  minRowsHint: (minRows) => `Phải còn ít nhất ${minRows} dòng`,
  loading: "Đang tải giỏ…",
  error: "Không tải được giỏ hàng",
  retry: "Thử lại",
};

const labels: PosTemplateLabels = {
  title: "Bán lẻ tại quầy",
  counter: "Quầy: Kho trung tâm",
  sessionLine: "Ca 12 · mở 500,000 đ · 3 hoá đơn",
  tabsLabel: "Hoá đơn đang mở",
  tabItem: (number) => `HĐ ${number}`,
  tabNew: "+ HĐ mới",
  searchLabel: "Tìm hoặc quét sản phẩm",
  searchPlaceholder: "Quét mã vạch hoặc gõ tên/mã/SKU (F3)…",
  searchMode: "Chế độ nhập",
  modeScan: "Quét mã",
  modeSearch: "Tìm tên/mã",
  modeQuantity: "Quét theo SL",
  cartEmpty: "Chưa có món nào — quét mã vạch hoặc gõ tên sản phẩm.",
  cartProduct: "Sản phẩm",
  cartQuantity: "SL",
  cartUnitPrice: "Đơn giá",
  cartLineDiscount: "CK dòng",
  cartAmount: "Thành tiền",
  shortcutHint: (
    <>
      <Kbd>F1</Kbd> hoá đơn mới · <Kbd>F3</Kbd> tìm SP · <Kbd>F4</Kbd> khách
      hàng · <Kbd>F6</Kbd> chiết khấu tổng · <Kbd>F8</Kbd> tiền mặt ·{" "}
      <Kbd>F9</Kbd> lưu · <Kbd>F10</Kbd> lưu + in. Quét 2 lần = SL 2.
    </>
  ),
  customerTitle: "Khách hàng (F4)",
  customerLabel: "Tên / SĐT / email",
  customerPlaceholder: "Khách vãng lai (bắt buộc chọn khách nếu ghi nợ).",
  paymentTitle: "Thanh toán",
  paymentMethod: "Phương thức thanh toán",
  paymentCash: "Tiền mặt",
  paymentTransfer: "Chuyển khoản",
  paymentCard: "Thẻ",
  save: "Lưu",
  saveAndPrint: "Lưu + in",
  loading: "Đang lưu…",
  retry: "Thử lại",
  errorTitle: "Không lưu được hoá đơn",
  errorDescription:
    "Lời gọi lưu hoá đơn thất bại. Kiểm tra kết nối rồi thử lại — hoá đơn chưa được tạo.",
  grid: gridLabels,
};

const INVOICES: PosInvoice[] = [
  { key: "bill-1", number: "1" },
  { key: "bill-2", number: "2" },
  { key: "bill-3", number: "3" },
];

const ROWS: PosCartRow[] = [
  {
    sku: "SKU-001",
    name: "Áo thun cotton",
    quantity: "2",
    unitPrice: "149000",
    discountAmount: "0",
    amount: "298000",
  },
  {
    sku: "SKU-002",
    name: "Quần jean",
    quantity: "1",
    unitPrice: "399000",
    discountAmount: "0",
    amount: "399000",
  },
  {
    sku: "SKU-003",
    name: "Giày thể thao",
    quantity: "3",
    unitPrice: "640000",
    discountAmount: "0",
    amount: "1920000",
  },
];

const TOTALS: Record<string, ReactNode> = {
  amount: money(2617000),
};

function PosStory({
  state = "default",
  narrow = false,
}: {
  state?: PosTemplateState;
  narrow?: boolean;
}) {
  return (
    <PosTemplate
      state={state}
      mode="scan"
      narrow={narrow}
      invoices={INVOICES}
      activeKey="bill-1"
      rows={state === "empty" ? [] : ROWS}
      totals={TOTALS}
      labels={labels}
    />
  );
}

const meta = {
  title: "Templates/POS",
  parameters: { layout: "fullscreen" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  name: "Default",
  render: () => <PosStory state="default" />,
};

export const Loading: Story = {
  name: "Loading",
  render: () => <PosStory state="loading" />,
};

export const Empty: Story = {
  name: "Empty",
  render: () => <PosStory state="empty" />,
};

export const Error: Story = {
  name: "Error",
  render: () => <PosStory state="error" />,
};

export const Narrow: Story = {
  name: "Narrow",
  parameters: {
    viewport: { defaultViewport: "posNarrow" },
    viewports: {
      posNarrow: { name: "POS narrow 1024", styles: { width: "1024px", height: "800px" } },
    },
  },
  render: () => <PosStory state="default" narrow />,
};
