import type { Meta, StoryObj } from "@storybook/nextjs-vite";
import { useState, type ReactNode } from "react";

import {
  TemplateEditor,
  type TemplateEditorLabels,
  type TemplateEditorProps,
  type TemplateField,
  type TemplateVariable,
} from "./TemplateEditor";

const LABELS: TemplateEditorLabels = {
  insert: (label) => `Chèn biến ${label}`,
  variables: "Biến có thể dùng",
  preview: "Xem trước",
  previewEmpty: "Chưa có nội dung để xem trước",
  sampleData: "Dữ liệu mẫu (chỉ để xem trước)",
  unknown: (names) => `Biến ngoài danh mục: ${names}`,
  unclosed: "Có dấu {{ chưa đóng",
  readOnly: "Chỉ đọc",
};

const FIELDS: TemplateField[] = [
  { key: "subject", label: "Tiêu đề", rows: 2, maxLength: 120 },
  { key: "body", label: "Nội dung", rows: 8, maxLength: 2000 },
];

const VARIABLES: TemplateVariable[] = [
  {
    name: "customer.name",
    label: "Tên khách hàng",
    group: "Khách hàng",
    required: true,
    sample: "Nguyễn Văn A",
  },
  {
    name: "customer.phone",
    label: "Số điện thoại",
    group: "Khách hàng",
    sample: "0901234567",
  },
  {
    name: "order.code",
    label: "Mã đơn hàng",
    group: "Đơn hàng",
    required: true,
    sample: "DH-2026-001",
  },
  {
    name: "order.total",
    label: "Tổng tiền",
    group: "Đơn hàng",
    sample: "1.470.000",
  },
  {
    name: "shop.name",
    label: "Tên cửa hàng",
    sample: "Cửa hàng Minh Anh",
  },
];

const INITIAL_VALUE: Record<string, string> = {
  subject: "Xác nhận đơn {{order.code}}",
  body: "Xin chào {{customer.name}},\nĐơn hàng {{order.code}} trị giá {{order.total}} đã được xác nhận.\nTrân trọng,\n{{shop.name}}",
};

function Demo({
  initialValue = INITIAL_VALUE,
  renderPreview,
}: {
  initialValue?: Record<string, string>;
  renderPreview?: TemplateEditorProps["renderPreview"];
}) {
  const [value, setValue] = useState<Record<string, string>>(initialValue);
  const [sample, setSample] = useState<Record<string, string>>({
    "customer.name": "Nguyễn Văn A",
    "order.code": "DH-2026-001",
    "order.total": "1.470.000",
    "shop.name": "Cửa hàng Minh Anh",
  });
  return (
    <div style={{ width: "100%", maxWidth: 1120 }}>
      <TemplateEditor
        fields={FIELDS}
        variables={VARIABLES}
        labels={LABELS}
        value={value}
        onChange={setValue}
        sampleData={sample}
        onSampleDataChange={setSample}
        renderPreview={renderPreview}
      />
    </div>
  );
}

const meta = {
  title: "Patterns/TemplateEditor",
  parameters: { layout: "padded" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  render: () => <Demo />,
};

export const InsertVariable: Story = {
  render: () => <Demo initialValue={{ subject: "", body: "" }} />,
};

export const UnknownVariable: Story = {
  render: () => (
    <Demo
      initialValue={{
        subject: "Thông báo {{order.code}}",
        body: "Xin chào {{customer.name}}, đơn hàng {{order.total_vnd}} đang giao tới {{address.full}}.",
      }}
    />
  ),
};

function renderPreview(
  value: Record<string, string>,
  sample: Record<string, string>
): ReactNode {
  const text = `${value.subject ?? ""}\n\n${value.body ?? ""}`
    .replace(/\{\{\s*([^{}]+?)\s*\}\}/g, (_match, name: string) =>
      sample[name] ?? ""
    )
    .trim();
  return (
    <div
      style={{
        whiteSpace: "pre-wrap",
        fontSize: "var(--font-size-base)",
        lineHeight: "var(--leading-normal)",
        color: "var(--text)",
      }}
    >
      {text}
    </div>
  );
}

export const Preview: Story = {
  render: () => <Demo renderPreview={renderPreview} />,
};
