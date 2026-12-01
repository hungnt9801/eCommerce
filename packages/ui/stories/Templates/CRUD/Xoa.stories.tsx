import { useState } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import {
  Alert,
  Button,
  Card,
  CardHeader,
  CardTitle,
  ConfirmDialog,
  DescriptionItem,
  DescriptionList,
  PageHeader,
  type ConfirmDialogProps,
  type PageHeaderLabels,
} from "../../../src/index";

/**
 * **Template `Templates/CRUD/Xoa`** (§3.6.3, BR-23). Trang chi tiết ngắn + nút
 * `Xoá` (danger) mở `ConfirmDialog` `requireTypedText` (tên bản ghi) → xác nhận
 * ⇒ `Toast` thành công (app điều hướng danh sách). Lỗi ⇒ hộp còn mở + `Alert
 * danger` + mã lỗi; bấm lặp ⇒ `ConfirmDialog` chống bấm đúp. Dữ liệu giả.
 */

const RECORD = {
  code: "SP-0001",
  name: "Áo thun cotton",
  category: "Thời trang",
  stock: 25,
};

const HEADER_LABELS: PageHeaderLabels = {
  breadcrumb: "Đường dẫn trang",
  back: "Quay lại",
};

const BASE_LABELS = {
  confirm: "Xoá",
  cancel: "Không",
};

const TYPED_LABELS = {
  confirm: "Xoá",
  cancel: "Không",
  typeToConfirm: (text: string) => `Gõ “${text}” để xác nhận`,
  confirmMismatch: "Chưa khớp",
};

type XoaVariant = "default" | "requireTyped" | "pending" | "error";

const NEVER: Promise<void> = new Promise(() => undefined);

function XoaPage({ variant = "default" }: { variant?: XoaVariant }) {
  const [open, setOpen] = useState(true);

  const dialogProps: ConfirmDialogProps =
    variant === "default"
      ? {
          open,
          onOpenChange: setOpen,
          title: "Xoá sản phẩm?",
          description: `Sản phẩm “${RECORD.name}” sẽ bị xoá khỏi danh sách.`,
          labels: BASE_LABELS,
          onConfirm: () => setOpen(false),
        }
      : variant === "pending"
        ? {
            open,
            onOpenChange: setOpen,
            title: "Xoá sản phẩm?",
            description: `Sản phẩm “${RECORD.name}” sẽ bị xoá khỏi danh sách.`,
            labels: TYPED_LABELS,
            requireTypedText: RECORD.name,
            pending: true,
            onConfirm: () => NEVER,
          }
        : variant === "error"
          ? {
              open,
              onOpenChange: setOpen,
              title: "Xoá sản phẩm?",
              description: `Sản phẩm “${RECORD.name}” sẽ bị xoá khỏi danh sách.`,
              labels: TYPED_LABELS,
              requireTypedText: RECORD.name,
              error: "eCommerce:Catalog:0007 — Không xoá được vì sản phẩm còn tồn kho.",
              onConfirm: () => NEVER,
            }
          : {
              open,
              onOpenChange: setOpen,
              title: "Xoá sản phẩm?",
              description: `Sản phẩm “${RECORD.name}” sẽ bị xoá khỏi danh sách.`,
              labels: TYPED_LABELS,
              requireTypedText: RECORD.name,
              onConfirm: () => setOpen(false),
            };

  return (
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
          { label: "Hàng hoá", href: "/products" },
          { label: "Sản phẩm", href: "/products" },
          { label: RECORD.code },
        ]}
        title="Xoá sản phẩm"
        description="Kiểm tra thông tin trước khi xoá. Thao tác này không hoàn tác được."
      />

      <Card as="section">
        <CardHeader>
          <CardTitle as="h2">Thông tin sản phẩm</CardTitle>
        </CardHeader>
        <DescriptionList columns={2}>
          <DescriptionItem term="Mã sản phẩm">{RECORD.code}</DescriptionItem>
          <DescriptionItem term="Tên sản phẩm">{RECORD.name}</DescriptionItem>
          <DescriptionItem term="Danh mục">{RECORD.category}</DescriptionItem>
          <DescriptionItem term="Tồn kho" numeric>
            {RECORD.stock}
          </DescriptionItem>
        </DescriptionList>
        <div style={{ marginTop: "var(--space-4)" }}>
          <Button
            type="button"
            variant="danger"
            onClick={() => setOpen(true)}
          >
            Xoá sản phẩm
          </Button>
        </div>
      </Card>

      <Alert tone="warning" title="Lưu ý">
        Sản phẩm còn tồn kho hoặc đã phát sinh đơn hàng sẽ không xoá được — hãy
        chuyển sang trạng thái “Ngừng bán”.
      </Alert>

      <ConfirmDialog {...dialogProps} />
    </main>
  );
}

const meta = {
  title: "Templates/CRUD/Xoa",
  parameters: { layout: "fullscreen" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  render: () => <XoaPage />,
};

export const RequireTyped: Story = {
  render: () => <XoaPage variant="requireTyped" />,
};

export const Pending: Story = {
  render: () => <XoaPage variant="pending" />,
};

export const Error: Story = {
  render: () => <XoaPage variant="error" />,
};
