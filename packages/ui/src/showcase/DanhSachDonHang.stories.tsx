import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { money } from "../lib/format";
import { Badge, type BadgeProps } from "../primitives/Badge/Badge";
import { Breadcrumb } from "../primitives/Breadcrumb/Breadcrumb";
import { Button } from "../primitives/Button/Button";
import { Card } from "../primitives/Card/Card";
import { Input } from "../primitives/Input/Input";
import { Link } from "../primitives/Link/Link";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "../primitives/Select/Select";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "../primitives/Tabs/Tabs";
import {
  Table,
  TableBody,
  TableCaption,
  TableCell,
  TableContainer,
  TableHead,
  TableHeader,
  TableRow,
} from "../primitives/Table/Table";
import "./showcase.css";

/**
 * Story "Mẫu màn" (S6 — BR-27): ghép **chỉ** primitive + token, dữ liệu giả
 * nằm trong chính story. Không phải primitive, không export qua `src/index.ts`.
 *
 * Bảng dùng `Table` (BR-30), khung thẻ dùng `Card` (BR-31), đầu trang dùng
 * `Breadcrumb` (BR-33), cột mã đơn dùng `Link` (BR-40) — không còn markup
 * `<table>` tự chế (04b §7).
 */

interface OrderRow {
  code: string;
  customer: string;
  date: string;
  status: string;
  tone: NonNullable<BadgeProps["tone"]>;
  total: number;
}

const ORDERS: OrderRow[] = [
  {
    code: "DH-1042",
    customer: "Nguyễn Thu Hà",
    date: "24/11/2026",
    status: "Chờ giao",
    tone: "warning",
    total: 1250000,
  },
  {
    code: "DH-1041",
    customer: "Trần Minh Quân",
    date: "24/11/2026",
    status: "Đang giao",
    tone: "info",
    total: 890000,
  },
  {
    code: "DH-1040",
    customer: "Lê Hoàng Yến",
    date: "23/11/2026",
    status: "Hoàn tất",
    tone: "success",
    total: 2400000,
  },
  {
    code: "DH-1039",
    customer: "Phạm Đức Anh",
    date: "23/11/2026",
    status: "Đã huỷ",
    tone: "danger",
    total: 460000,
  },
  {
    code: "DH-1038",
    customer: "Võ Thị Mai",
    date: "22/11/2026",
    status: "Hoàn tất",
    tone: "success",
    total: 3150000,
  },
  {
    code: "DH-1037",
    customer: "Đặng Quốc Bảo",
    date: "22/11/2026",
    status: "Chờ giao",
    tone: "warning",
    total: 780000,
  },
];

const TABS = [
  { value: "all", label: "Tất cả", count: 12 },
  { value: "pending", label: "Chờ giao", count: 5 },
  { value: "done", label: "Hoàn tất", count: 7 },
];

const BREADCRUMB = [
  { label: "Tổng quan", href: "/" },
  { label: "Đơn hàng", href: "/don-hang" },
  { label: "Danh sách" },
];

/**
 * Cột tiền: căn phải + chữ số đều (S5 — `--font-variant-numeric`).
 * Khai báo module-level để cổng BR-27 `grep -c` đếm đúng 1 dòng.
 */
const moneyCss =
  ".showcase-money { text-align: right; font-variant-numeric: var(--font-variant-numeric); }";

function DanhSachPage() {
  return (
    <main className="showcase-page">
      <style>{moneyCss}</style>
      <header className="showcase-page__header">
        <div className="showcase-page__heading">
          <Breadcrumb aria-label="Đường dẫn trang" items={BREADCRUMB} />
          <h1 className="showcase-page__title">Đơn hàng</h1>
          <p className="showcase-page__subtitle">Cập nhật 24/11/2026 · 128 đơn</p>
        </div>
      </header>

      <Tabs defaultValue="all">
        <TabsList aria-label="Lọc theo trạng thái">
          {TABS.map((tab) => (
            <TabsTrigger key={tab.value} value={tab.value} count={tab.count}>
              {tab.label}
            </TabsTrigger>
          ))}
        </TabsList>

        <TabsContent value="all">
          <Card className="showcase-order-card">
            <div className="showcase-toolbar">
              <div className="showcase-toolbar__search">
                <Input
                  type="search"
                  aria-label="Tìm đơn hàng"
                  placeholder="Tìm mã đơn, khách hàng…"
                />
              </div>
              <div className="showcase-toolbar__filter">
                <Select>
                  <SelectTrigger aria-label="Trạng thái đơn">
                    <SelectValue placeholder="Tất cả trạng thái" />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="all">Tất cả trạng thái</SelectItem>
                    <SelectItem value="pending">Chờ giao</SelectItem>
                    <SelectItem value="shipping">Đang giao</SelectItem>
                    <SelectItem value="done">Hoàn tất</SelectItem>
                    <SelectItem value="cancelled">Đã huỷ</SelectItem>
                  </SelectContent>
                </Select>
              </div>
              <div className="showcase-toolbar__actions">
                <Button variant="secondary">Lọc</Button>
                <Button variant="primary">Thêm mới</Button>
              </div>
            </div>

            <TableContainer>
              <Table>
                <TableCaption visuallyHidden>Danh sách đơn hàng</TableCaption>
                <TableHeader>
                  <TableRow>
                    <TableHead>Mã đơn</TableHead>
                    <TableHead>Khách hàng</TableHead>
                    <TableHead>Ngày</TableHead>
                    <TableHead>Trạng thái</TableHead>
                    <TableHead numeric>Tổng tiền (₫)</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {ORDERS.map((order) => (
                    <TableRow key={order.code}>
                      <TableCell className="showcase-code">
                        <Link href={`/don-hang/${order.code}`}>{order.code}</Link>
                      </TableCell>
                      <TableCell>{order.customer}</TableCell>
                      <TableCell>{order.date}</TableCell>
                      <TableCell>
                        <Badge tone={order.tone} size="sm" dot>
                          {order.status}
                        </Badge>
                      </TableCell>
                      <TableCell numeric className="showcase-money">
                        {money(order.total)}
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>

            <nav className="showcase-pagination" aria-label="Phân trang đơn hàng">
              <span>1–20 / 128 đơn</span>
              <Button variant="secondary" size="sm" disabled>
                Trước
              </Button>
              <Button variant="secondary" size="sm">
                Sau
              </Button>
            </nav>
          </Card>
        </TabsContent>

        <TabsContent value="pending">
          <p className="showcase-page__subtitle">5 đơn đang chờ giao.</p>
        </TabsContent>

        <TabsContent value="done">
          <p className="showcase-page__subtitle">7 đơn đã hoàn tất.</p>
        </TabsContent>
      </Tabs>
    </main>
  );
}

const meta = {
  title: "Showcase/DanhSachDonHang",
  parameters: { layout: "fullscreen" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  render: () => <DanhSachPage />,
};

export const Dark: Story = {
  render: () => (
    <div data-theme="dark">
      <DanhSachPage />
    </div>
  ),
};

export const Compact: Story = {
  render: () => (
    <div data-density="compact">
      <DanhSachPage />
    </div>
  ),
};
