import type { ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { PageHeader, type PageHeaderLabels } from "./PageHeader";
import { Button } from "../../primitives/Button/Button";

const labels: PageHeaderLabels = {
  breadcrumb: "Đường dẫn",
  back: "Quay lại",
};

function Section({
  title,
  theme,
  density,
  children,
}: {
  title: string;
  theme?: "light" | "dark";
  density?: "comfortable" | "compact";
  children: ReactNode;
}) {
  return (
    <section
      data-theme={theme}
      data-density={density}
      style={{
        background: "var(--surface-app)",
        color: "var(--text)",
        padding: "var(--space-6)",
        marginBottom: "var(--space-4)",
      }}
    >
      <div
        style={{
          fontFamily: "var(--font)",
          fontSize: "var(--font-size-sm)",
          fontWeight: "var(--fw-semibold)",
          marginBottom: "var(--space-3)",
        }}
      >
        {title}
      </div>
      {children}
    </section>
  );
}

function DefaultHeader() {
  return (
    <PageHeader
      labels={labels}
      breadcrumb={[
        { label: "Trang chủ", href: "/" },
        { label: "Hàng hoá", href: "/products" },
        { label: "Danh sách sản phẩm" },
      ]}
      title="Danh sách sản phẩm"
      description="Quản lý toàn bộ hàng hoá, tồn kho và giá bán trên mọi kênh."
      actions={
        <>
          <Button variant="secondary">Nhập Excel</Button>
          <Button variant="primary">Thêm sản phẩm</Button>
        </>
      }
    />
  );
}

const meta = {
  title: "Patterns/PageHeader",
  component: PageHeader,
  parameters: { layout: "fullscreen" },
  args: { labels, title: "Danh sách sản phẩm" },
} satisfies Meta<typeof PageHeader>;

export default meta;

type Story = StoryObj<typeof meta>;

export const MacDinh: Story = {
  name: "Mặc định (sáng)",
  render: () => <DefaultHeader />,
};

export const Toi: Story = {
  name: "Tối",
  globals: { theme: "Tối" },
  render: () => (
    <Section title="Theme tối" theme="dark">
      <DefaultHeader />
    </Section>
  ),
};

export const Compact: Story = {
  name: "Compact",
  globals: { density: "compact" },
  render: () => (
    <Section title="Mật độ compact" density="compact">
      <DefaultHeader />
    </Section>
  ),
};

export const AllStates: Story = {
  name: "AllStates",
  render: () => (
    <>
      <Section title="Sáng — comfortable" theme="light">
        <DefaultHeader />
      </Section>
      <Section title="Tối — comfortable" theme="dark">
        <DefaultHeader />
      </Section>
      <Section title="Sáng — compact" theme="light" density="compact">
        <DefaultHeader />
      </Section>
      <Section title="Tối — compact" theme="dark" density="compact">
        <DefaultHeader />
      </Section>
    </>
  ),
};

export const WithBack: Story = {
  name: "Có nút quay lại",
  render: () => (
    <PageHeader
      labels={labels}
      backHref="/products"
      title="Áo thun cotton"
      description="Mã hàng SP-0001 · Cập nhật 5 phút trước"
      actions={<Button variant="primary">Lưu</Button>}
    />
  ),
};

export const Minimal: Story = {
  name: "Chỉ tiêu đề",
  render: () => <PageHeader labels={labels} title="Báo cáo doanh thu" />,
};

export const LongTitle: Story = {
  name: "Tiêu đề dài",
  render: () => (
    <div style={{ maxWidth: 360 }}>
      <PageHeader
        labels={labels}
        title="Danh sách phiếu nhập kho chờ duyệt của chi nhánh Hà Nội"
        description="Mô tả dài sẽ xuống dòng mà không đẩy nút hành động ra khỏi khung hẹp."
        actions={<Button variant="primary">Duyệt</Button>}
      />
    </div>
  ),
};
