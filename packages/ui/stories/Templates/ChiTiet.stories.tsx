import type { ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import {
  Alert,
  Badge,
  Button,
  Card,
  CardHeader,
  CardTitle,
  DetailLayout,
  DescriptionItem,
  DescriptionList,
  PageHeader,
  PageTabs,
  Separator,
  Skeleton,
  Timeline,
  type BadgeProps,
  type BreadcrumbEntry,
  type PageHeaderLabels,
  type PageTabsItem,
  type PageTabsLabels,
  type TimelineItem,
  type TimelineLabels,
} from "../../src/index";

/**
 * **Template `Templates/ChiTiet`** (BR-24, §6.13). `PageHeader` (kèm
 * `Breadcrumb`) → `PageTabs` **động theo trạng thái** (caller truyền `tabs`;
 * tab ẩn khi không áp dụng, vd đơn tự vận chuyển ẩn "Lịch trình") →
 * `DetailLayout` (main: `DescriptionList` + `Card`; rail: `Timeline` + hành
 * động). Dữ liệu giả tất định trong story, không gọi API.
 */

const headerLabels: PageHeaderLabels = {
  breadcrumb: "Đường dẫn trang",
  back: "Quay lại",
};

const tabsLabels: PageTabsLabels = { nav: "Mục chi tiết" };

const timelineLabels: TimelineLabels = {
  empty: "Chưa có hoạt động",
  loadMore: "Xem thêm",
  retry: "Thử lại",
  error: "Có lỗi xảy ra",
  loading: "Đang tải…",
  tone: (tone) =>
    ({
      info: "Thông tin",
      success: "Hoàn tất",
      warning: "Cảnh báo",
      danger: "Lỗi",
    })[tone],
};

/**
 * Tab **sinh theo trạng thái** đơn: đơn tự vận chuyển không có chặng đối tác
 * nên ẩn tab "Lịch trình" (BR-24). Caller chọn danh sách, `PageTabs` chỉ hiện.
 */
function orderDetailTabs(selfShipping: boolean): PageTabsItem[] {
  const tabs: PageTabsItem[] = [
    { value: "tong-quan", label: "Tổng quan", href: "#tong-quan" },
    { value: "san-pham", label: "Sản phẩm", count: 3, href: "#san-pham" },
    { value: "thanh-toan", label: "Thanh toán", href: "#thanh-toan" },
    { value: "lich-trinh", label: "Lịch trình", href: "#lich-trinh" },
    { value: "lich-su", label: "Lịch sử", href: "#lich-su" },
  ];
  return selfShipping
    ? tabs.filter((tab) => tab.value !== "lich-trinh")
    : tabs;
}

const phieuKhoTabs: PageTabsItem[] = [
  { value: "tong-quan", label: "Tổng quan", href: "#tong-quan" },
  { value: "chung-tu", label: "Chứng từ", count: 2, href: "#chung-tu" },
];

const donHangTimeline: TimelineItem[] = [
  {
    id: "1",
    time: "2026-11-24T09:12:00+07:00",
    title: "Tạo đơn hàng",
    actor: "Nguyễn Thu Hà",
    tone: "success",
  },
  {
    id: "2",
    time: "2026-11-24T09:40:00+07:00",
    title: "Xác nhận thanh toán",
    actor: "Hệ thống",
    description: "Chuyển khoản 1.250.000 ₫",
    tone: "info",
  },
  {
    id: "3",
    time: "2026-11-24T14:20:00+07:00",
    title: "Bàn giao vận chuyển",
    actor: "GHN",
    tone: "warning",
  },
  {
    id: "4",
    time: "2026-11-25T08:12:00+07:00",
    title: "Giao thành công",
    actor: "GHN",
    tone: "success",
  },
];

const phieuKhoTimeline: TimelineItem[] = [
  {
    id: "1",
    time: "2026-11-22T08:00:00+07:00",
    title: "Tạo phiếu nhập",
    actor: "Trần Minh Quân",
    tone: "info",
  },
  {
    id: "2",
    time: "2026-11-22T10:30:00+07:00",
    title: "Chờ duyệt",
    actor: "Kế toán kho",
    tone: "warning",
  },
];

interface InfoRow {
  term: string;
  value: ReactNode;
  numeric?: boolean;
}

function InfoCard({ title, rows }: { title: string; rows: InfoRow[] }) {
  return (
    <Card>
      <CardHeader>
        <CardTitle as="h2">{title}</CardTitle>
      </CardHeader>
      <DescriptionList columns={2}>
        {rows.map((row) => (
          <DescriptionItem key={row.term} term={row.term} numeric={row.numeric}>
            {row.value}
          </DescriptionItem>
        ))}
      </DescriptionList>
    </Card>
  );
}

function MainSkeleton() {
  return (
    <Card aria-busy="true">
      <CardHeader>
        <CardTitle as="h2">Đang tải thông tin…</CardTitle>
      </CardHeader>
      <div style={{ display: "grid", gap: "var(--space-3)" }}>
        <Skeleton height={14} width="60%" />
        <Skeleton height={14} width="80%" />
        <Skeleton height={14} width="50%" />
        <Skeleton height={14} width="70%" />
      </div>
    </Card>
  );
}

interface ChiTietProps {
  breadcrumb: BreadcrumbEntry[];
  title: string;
  description: string;
  statusLabel: string;
  statusTone: NonNullable<BadgeProps["tone"]>;
  tabs: PageTabsItem[];
  activeTab: string;
  main: ReactNode;
  timeline: TimelineItem[];
  actions: ReactNode;
  loading?: boolean;
  error?: boolean;
}

function ChiTietPage({
  breadcrumb,
  title,
  description,
  statusLabel,
  statusTone,
  tabs,
  activeTab,
  main,
  timeline,
  actions,
  loading = false,
  error = false,
}: ChiTietProps) {
  return (
    <main
      style={{
        display: "grid",
        gap: "var(--space-4)",
        padding: "var(--space-6)",
      }}
    >
      <PageHeader
        labels={headerLabels}
        breadcrumb={breadcrumb}
        title={title}
        description={description}
        actions={<Badge tone={statusTone}>{statusLabel}</Badge>}
      />

      <PageTabs items={tabs} value={activeTab} labels={tabsLabels} />

      <DetailLayout
        main={
          loading ? (
            <MainSkeleton />
          ) : error ? (
            <Alert tone="danger" title="Không tải được dữ liệu">
              Đã xảy ra lỗi khi tải chi tiết. Vui lòng thử lại.
            </Alert>
          ) : (
            main
          )
        }
        rail={
          <Card>
            <CardHeader>
              <CardTitle as="h2">Hoạt động</CardTitle>
            </CardHeader>
            <Timeline
              items={loading || error ? [] : timeline}
              loading={loading}
              error={error}
              onRetry={() => {}}
              labels={timelineLabels}
            />
            <Separator />
            <div
              style={{
                display: "flex",
                flexDirection: "column",
                gap: "var(--space-2)",
                marginTop: "var(--space-3)",
              }}
            >
              {actions}
            </div>
          </Card>
        }
      />
    </main>
  );
}

const meta = {
  title: "Templates/ChiTiet",
  parameters: { layout: "fullscreen" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const DonHang: Story = {
  name: "DonHang",
  render: () => (
    <ChiTietPage
      breadcrumb={[
        { label: "Tổng quan", href: "/" },
        { label: "Đơn hàng", href: "/orders" },
        { label: "DH-1042" },
      ]}
      title="Đơn hàng DH-1042"
      description="Tạo lúc 09:12 24/11/2026 · Nguyễn Thu Hà"
      statusLabel="Chờ giao"
      statusTone="warning"
      tabs={orderDetailTabs(false)}
      activeTab="tong-quan"
      main={
        <div style={{ display: "grid", gap: "var(--space-4)" }}>
          <InfoCard
            title="Thông tin đơn hàng"
            rows={[
              { term: "Mã đơn", value: "DH-1042" },
              { term: "Khách hàng", value: "Nguyễn Thu Hà" },
              { term: "Ngày đặt", value: "24/11/2026" },
              { term: "Thanh toán", value: "Chuyển khoản" },
              { term: "Tổng tiền", value: "1.250.000 ₫", numeric: true },
              { term: "Trạng thái", value: "Chờ giao" },
            ]}
          />
          <InfoCard
            title="Ghi chú"
            rows={[
              {
                term: "Ghi chú giao hàng",
                value: "Giao giờ hành chính, gọi trước 15 phút.",
              },
              { term: "Kênh bán", value: "Website" },
            ]}
          />
        </div>
      }
      timeline={donHangTimeline}
      actions={
        <>
          <Button variant="primary">Duyệt đơn</Button>
          <Button variant="danger">Huỷ đơn</Button>
        </>
      }
    />
  ),
};

export const PhieuKho: Story = {
  name: "PhieuKho",
  render: () => (
    <ChiTietPage
      breadcrumb={[
        { label: "Tổng quan", href: "/" },
        { label: "Kho", href: "/inventory" },
        { label: "PN-0087" },
      ]}
      title="Phiếu nhập kho PN-0087"
      description="Tạo lúc 08:00 22/11/2026 · Trần Minh Quân"
      statusLabel="Chờ duyệt"
      statusTone="info"
      tabs={phieuKhoTabs}
      activeTab="tong-quan"
      main={
        <div style={{ display: "grid", gap: "var(--space-4)" }}>
          <InfoCard
            title="Thông tin phiếu kho"
            rows={[
              { term: "Mã phiếu", value: "PN-0087" },
              { term: "Kho nhập", value: "Kho Hà Nội" },
              { term: "Ngày nhập", value: "22/11/2026" },
              { term: "Người tạo", value: "Trần Minh Quân" },
              { term: "Tổng số lượng", value: "1.250", numeric: true },
              { term: "Số mặt hàng", value: "8", numeric: true },
            ]}
          />
          <InfoCard
            title="Chứng từ đính kèm"
            rows={[
              { term: "Hoá đơn NCC", value: "HD-2291.pdf" },
              { term: "Biên bản giao nhận", value: "BB-0450.pdf" },
            ]}
          />
        </div>
      }
      timeline={phieuKhoTimeline}
      actions={
        <>
          <Button variant="primary">Duyệt phiếu</Button>
          <Button variant="secondary">In phiếu</Button>
        </>
      }
    />
  ),
};

export const Loading: Story = {
  name: "Loading",
  render: () => (
    <ChiTietPage
      breadcrumb={[
        { label: "Tổng quan", href: "/" },
        { label: "Đơn hàng", href: "/orders" },
        { label: "DH-1042" },
      ]}
      title="Đơn hàng DH-1042"
      description="Đang tải…"
      statusLabel="Đang tải"
      statusTone="neutral"
      tabs={orderDetailTabs(false)}
      activeTab="tong-quan"
      main={null}
      timeline={[]}
      actions={<Button variant="primary" disabled>Duyệt đơn</Button>}
      loading
    />
  ),
};

export const Error: Story = {
  name: "Error",
  render: () => (
    <ChiTietPage
      breadcrumb={[
        { label: "Tổng quan", href: "/" },
        { label: "Đơn hàng", href: "/orders" },
        { label: "DH-1042" },
      ]}
      title="Đơn hàng DH-1042"
      description="Không tải được"
      statusLabel="Lỗi"
      statusTone="danger"
      tabs={orderDetailTabs(false)}
      activeTab="tong-quan"
      main={null}
      timeline={[]}
      actions={<Button variant="secondary">Thử lại</Button>}
      error
    />
  ),
};
