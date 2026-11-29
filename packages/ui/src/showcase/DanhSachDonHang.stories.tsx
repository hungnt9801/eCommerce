import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { money } from "../lib/format";
import { Badge, type BadgeProps } from "../primitives/Badge/Badge";
import { Button } from "../primitives/Button/Button";
import { Input } from "../primitives/Input/Input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "../primitives/Select/Select";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "../primitives/Tabs/Tabs";
import "./showcase.css";

/**
 * Story "Mẫu màn" (S6 — BR-27): ghép **chỉ** primitive + token, dữ liệu giả
 * nằm trong chính story. Không phải primitive, không export qua `src/index.ts`.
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
        <h1 className="showcase-page__title">Đơn hàng</h1>
        <p className="showcase-page__subtitle">Cập nhật 24/11/2026 · 128 đơn</p>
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
          <div className="showcase-card">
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

            <div className="showcase-table-wrap">
              <table className="showcase-table">
                <caption className="showcase-sr-only">Danh sách đơn hàng</caption>
                <thead>
                  <tr>
                    <th scope="col">Mã đơn</th>
                    <th scope="col">Khách hàng</th>
                    <th scope="col">Ngày</th>
                    <th scope="col">Trạng thái</th>
                    <th scope="col" className="showcase-col-money">
                      Tổng tiền (₫)
                    </th>
                  </tr>
                </thead>
                <tbody>
                  {ORDERS.map((order) => (
                    <tr key={order.code}>
                      <td className="showcase-code">{order.code}</td>
                      <td>{order.customer}</td>
                      <td>{order.date}</td>
                      <td>
                        <Badge tone={order.tone} size="sm" dot>
                          {order.status}
                        </Badge>
                      </td>
                      <td className="showcase-money">{money(order.total)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <nav className="showcase-pagination" aria-label="Phân trang đơn hàng">
              <span>1–20 / 128 đơn</span>
              <Button variant="secondary" size="sm" disabled>
                Trước
              </Button>
              <Button variant="secondary" size="sm">Sau</Button>
            </nav>
          </div>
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
