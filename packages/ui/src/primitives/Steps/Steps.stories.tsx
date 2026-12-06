import type { CSSProperties } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Steps, type StepItem, type StepsLabels } from "./Steps";

const LABELS: StepsLabels = {
  statusComplete: "Hoàn thành",
  statusCurrent: "Đang thực hiện",
  statusUpcoming: "Chưa tới",
  statusError: "Có lỗi",
};

const ITEMS: StepItem[] = [
  { title: "Kết nối", description: "Nhập thông tin shop", status: "complete" },
  { title: "Xác thực", description: "Đăng nhập sàn", status: "current" },
  { title: "Đồng bộ", description: "Kéo đơn và tồn", status: "upcoming" },
];

const ERROR_ITEMS: StepItem[] = [
  { title: "Tạo lô", status: "complete" },
  { title: "Ký số", status: "error" },
  { title: "Phát hành", status: "upcoming" },
];

const meta = {
  title: "Primitives/Steps",
  component: Steps,
  parameters: { layout: "centered" },
  args: {
    "aria-label": "Tiến trình kết nối sàn",
    items: ITEMS,
    labels: LABELS,
  },
} satisfies Meta<typeof Steps>;

export default meta;

type Story = StoryObj<typeof meta>;

const panel: CSSProperties = {
  display: "flex",
  flexDirection: "column",
  gap: "var(--space-6)",
  width: 720,
  padding: "var(--space-4)",
  background: "var(--surface-app)",
  color: "var(--text)",
  fontFamily: "var(--font)",
};

const caption: CSSProperties = {
  fontSize: "var(--font-size-sm)",
  fontWeight: "var(--fw-semibold)",
  margin: "0 0 var(--space-3)",
};

function Sample() {
  return (
    <>
      <div>
        <p style={caption}>Ngang</p>
        <Steps
          aria-label="Tiến trình kết nối sàn"
          items={ITEMS}
          labels={LABELS}
        />
      </div>
      <div>
        <p style={caption}>Dọc</p>
        <Steps
          aria-label="Tiến trình phát hành hoá đơn"
          items={ERROR_ITEMS}
          labels={LABELS}
          orientation="vertical"
        />
      </div>
    </>
  );
}

export const Default: Story = {};

export const AllStates: Story = {
  parameters: { layout: "fullscreen" },
  render: () => (
    <div style={panel}>
      <section data-theme="light">
        <p style={caption}>Sáng — comfortable</p>
        <Sample />
      </section>
      <section data-theme="dark">
        <p style={caption}>Tối — comfortable</p>
        <Sample />
      </section>
      <section data-density="compact">
        <p style={caption}>Sáng — compact</p>
        <Sample />
      </section>
    </div>
  ),
};
