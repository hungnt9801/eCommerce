import { useEffect, useState, type ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import {
  Badge,
  Button,
  Card,
  CardDescription,
  CardHeader,
  CardTitle,
  FormField,
  Input,
  PageHeader,
  PageSkeleton,
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
  Textarea,
  Toast,
  ToastProvider,
  type PageHeaderLabels,
} from "../../src/index";

/**
 * **Template `Templates/CaiDat`** (§3.6.5, BR-23). Hai cột `240px minmax(0,1fr)`
 * gap `--space-6`: menu trái (mục chọn nền `--primary-soft` + vạch trái 2px
 * `--action-primary`) và các `Card` cài đặt bên phải — **mỗi Card một nút lưu
 * riêng**, `dirty` chỉ báo trong Card. ≤1024 menu thành `Select`, lưới một cột.
 * Dữ liệu giả, không gọi API.
 */

const HEADER_LABELS: PageHeaderLabels = {
  breadcrumb: "Đường dẫn trang",
  back: "Quay lại",
};

interface Section {
  key: string;
  label: string;
}

const SECTIONS: Section[] = [
  { key: "shop", label: "Cửa hàng" },
  { key: "payment", label: "Thanh toán" },
  { key: "shipping", label: "Vận chuyển" },
  { key: "notify", label: "Thông báo" },
];

function useNarrow(): boolean {
  const [narrow, setNarrow] = useState(false);
  useEffect(() => {
    if (
      typeof window === "undefined" ||
      typeof window.matchMedia !== "function"
    ) {
      return;
    }
    const query = window.matchMedia("(max-width: 1024px)");
    const update = () => setNarrow(query.matches);
    update();
    query.addEventListener?.("change", update);
    return () => query.removeEventListener?.("change", update);
  }, []);
  return narrow;
}

interface SettingsCardProps {
  title: string;
  description: string;
  dirty?: boolean;
  children: ReactNode;
}

function SettingsCard({ title, description, dirty = false, children }: SettingsCardProps) {
  return (
    <Card as="section">
      <CardHeader>
        <div
          style={{
            display: "flex",
            alignItems: "center",
            justifyContent: "space-between",
            gap: "var(--space-3)",
          }}
        >
          <div>
            <CardTitle as="h2">{title}</CardTitle>
            <CardDescription>{description}</CardDescription>
          </div>
          {dirty ? <Badge tone="warning">Chưa lưu</Badge> : null}
        </div>
      </CardHeader>

      <div style={{ display: "grid", gap: "var(--space-4)" }}>{children}</div>

      <div
        style={{
          display: "flex",
          justifyContent: "flex-end",
          marginTop: "var(--space-4)",
        }}
      >
        <Button type="button" variant="primary" size="sm" disabled={!dirty}>
          Lưu
        </Button>
      </div>
    </Card>
  );
}

function ShopCards({ dirty }: { dirty: boolean }) {
  return (
    <>
      <SettingsCard
        title="Thông tin cửa hàng"
        description="Tên và thông tin hiển thị trên hoá đơn, trang bán hàng."
        dirty={dirty}
      >
        <FormField label="Tên cửa hàng" hint="Hiển thị trên hoá đơn và phiếu giao.">
          <Input defaultValue="Cửa hàng Minh Anh" />
        </FormField>
        <FormField label="Số điện thoại">
          <Input defaultValue="0943396829" inputMode="tel" />
        </FormField>
        <FormField label="Email liên hệ">
          <Input defaultValue="lienhe@minhanh.vn" type="email" />
        </FormField>
      </SettingsCard>

      <SettingsCard
        title="Địa chỉ & thời gian"
        description="Địa chỉ lấy hàng và múi giờ hiển thị."
        dirty={dirty}
      >
        <FormField label="Địa chỉ">
          <Textarea defaultValue="Số 12 Nguyễn Huệ, Quận 1, TP. Hồ Chí Minh" rows={3} />
        </FormField>
        <FormField label="Múi giờ" hint="Dùng cho báo cáo và nhật ký.">
          <Input defaultValue="Asia/Ho_Chi_Minh" readOnly />
        </FormField>
      </SettingsCard>
    </>
  );
}

function PaymentCards({ dirty }: { dirty: boolean }) {
  return (
    <SettingsCard
      title="Tài khoản ngân hàng"
      description="Tài khoản nhận tiền và thông tin hiển thị khi khách chuyển khoản."
      dirty={dirty}
    >
      <FormField label="Ngân hàng">
        <Input defaultValue="Vietcombank" readOnly />
      </FormField>
      <FormField label="Số tài khoản">
        <Input defaultValue="0071000123456" inputMode="numeric" />
      </FormField>
      <FormField label="Chủ tài khoản">
        <Input defaultValue="NGUYEN THU HA" />
      </FormField>
    </SettingsCard>
  );
}

function ShippingCards({ dirty }: { dirty: boolean }) {
  return (
    <SettingsCard
      title="Đơn vị vận chuyển"
      description="Chọn đơn vị mặc định khi tạo vận đơn."
      dirty={dirty}
    >
      <FormField label="Đơn vị mặc định">
        <Input defaultValue="GHN - Giao Hàng Nhanh" readOnly />
      </FormField>
      <FormField label="Khối lượng mặc định (gram)">
        <Input defaultValue="500" inputMode="numeric" />
      </FormField>
    </SettingsCard>
  );
}

function NotifyCards({ dirty }: { dirty: boolean }) {
  return (
    <SettingsCard
      title="Thông báo đơn hàng"
      description="Mẫu tin nhắn gửi khách khi đơn đổi trạng thái."
      dirty={dirty}
    >
      <FormField label="Kênh gửi">
        <Input defaultValue="Zalo OA + SMS" readOnly />
      </FormField>
      <FormField label="Nội dung xác nhận đơn">
        <Textarea
          defaultValue="Cảm ơn bạn đã đặt hàng. Đơn {{MaDon}} đang được chuẩn bị."
          rows={4}
        />
      </FormField>
    </SettingsCard>
  );
}

interface CaiDatProps {
  variant?: "default" | "dirty" | "saved" | "loading";
}

function CaiDatPage({ variant = "default" }: CaiDatProps) {
  const narrow = useNarrow();
  const [active, setActive] = useState("shop");

  const loading = variant === "loading";
  const dirty = variant === "dirty" || variant === "saved";
  const saved = variant === "saved";

  const cards =
    active === "payment" ? (
      <PaymentCards dirty={dirty} />
    ) : active === "shipping" ? (
      <ShippingCards dirty={dirty} />
    ) : active === "notify" ? (
      <NotifyCards dirty={dirty} />
    ) : (
      <ShopCards dirty={dirty} />
    );

  const content = (
    <main
      style={{
        display: "grid",
        gap: "var(--space-4)",
        padding: "var(--space-6)",
      }}
    >
      <PageHeader
        labels={HEADER_LABELS}
        breadcrumb={[
          { label: "Tổng quan", href: "/" },
          { label: "Cài đặt" },
        ]}
        title="Cài đặt"
        description="Thay đổi thông tin cửa hàng, thanh toán, vận chuyển và thông báo."
      />

      {loading ? (
        <PageSkeleton variant="form" label="Đang tải cài đặt…" />
      ) : (
        <div
          style={{
            display: "grid",
            gridTemplateColumns: narrow ? "minmax(0,1fr)" : "240px minmax(0,1fr)",
            gap: "var(--space-6)",
            alignItems: "start",
          }}
        >
          {narrow ? (
            <Select value={active} onValueChange={setActive}>
              <SelectTrigger aria-label="Mục cài đặt" style={{ width: "100%" }}>
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {SECTIONS.map((section) => (
                  <SelectItem key={section.key} value={section.key}>
                    {section.label}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          ) : (
            <nav
              aria-label="Mục cài đặt"
              style={{ display: "grid", gap: "var(--space-1)" }}
            >
              {SECTIONS.map((section) => {
                const selected = section.key === active;
                return (
                  <button
                    key={section.key}
                    type="button"
                    onClick={() => setActive(section.key)}
                    aria-current={selected ? "page" : undefined}
                    style={{
                      display: "block",
                      width: "100%",
                      textAlign: "left",
                      padding: "var(--space-2) var(--space-3)",
                      border: 0,
                      borderLeft: "2px solid",
                      borderLeftColor: selected
                        ? "var(--action-primary)"
                        : "transparent",
                      background: selected ? "var(--primary-soft)" : "transparent",
                      color: selected ? "var(--text)" : "var(--text-muted-strong)",
                      fontWeight: selected ? 600 : 400,
                      cursor: "pointer",
                    }}
                  >
                    {section.label}
                  </button>
                );
              })}
            </nav>
          )}

          <div style={{ display: "grid", gap: "var(--space-4)" }}>{cards}</div>
        </div>
      )}
    </main>
  );

  if (!saved) {
    return content;
  }

  return (
    <ToastProvider>
      {content}
      <Toast open tone="success" message="Đã lưu cài đặt cửa hàng." />
    </ToastProvider>
  );
}

const meta = {
  title: "Templates/CaiDat",
  parameters: { layout: "fullscreen" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  render: () => <CaiDatPage />,
};

export const Dirty: Story = {
  render: () => <CaiDatPage variant="dirty" />,
};

export const Saved: Story = {
  render: () => <CaiDatPage variant="saved" />,
};

export const Loading: Story = {
  render: () => <CaiDatPage variant="loading" />,
};
