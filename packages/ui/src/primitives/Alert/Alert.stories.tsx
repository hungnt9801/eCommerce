import type { CSSProperties, ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Alert, type AlertTone } from "./Alert";

const TONES: AlertTone[] = ["info", "success", "warning", "danger"];

const TONE_TITLE: Record<AlertTone, string> = {
  info: "Thông tin",
  success: "Thành công",
  warning: "Cảnh báo",
  danger: "Lỗi",
};

const TONE_BODY: Record<AlertTone, string> = {
  info: "Đang đồng bộ dữ liệu từ sàn TMĐT.",
  success: "Đã lưu cấu hình cửa hàng.",
  warning: "Tồn kho một số mặt hàng dưới định mức.",
  danger: "Không kết nối được sàn. Vui lòng thử lại.",
};

const meta = {
  title: "Primitives/Alert",
  component: Alert,
  parameters: { layout: "padded" },
  args: {
    tone: "info",
    title: TONE_TITLE.info,
    children: TONE_BODY.info,
  },
  argTypes: {
    tone: { control: "select", options: TONES },
  },
} satisfies Meta<typeof Alert>;

export default meta;

type Story = StoryObj<typeof meta>;

const panel: CSSProperties = {
  padding: "var(--space-4)",
  background: "var(--surface-app)",
  color: "var(--text)",
  fontFamily: "var(--font)",
};

function StateBlock({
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
        borderRadius: "var(--radius)",
        padding: "var(--space-4)",
        marginBottom: "var(--space-4)",
      }}
    >
      <div
        style={{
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

function Sample() {
  return (
    <div style={{ display: "grid", gap: "var(--space-3)" }}>
      {TONES.map((tone) => (
        <Alert
          key={tone}
          tone={tone}
          title={TONE_TITLE[tone]}
          onDismiss={() => undefined}
          labels={{ dismiss: "Đóng" }}
        >
          {TONE_BODY[tone]}
        </Alert>
      ))}
    </div>
  );
}

export const Default: Story = {
  render: (args) => (
    <div style={panel}>
      <Alert {...args} />
    </div>
  ),
};

export const AllStates: Story = {
  parameters: { layout: "fullscreen" },
  render: () => (
    <div style={panel}>
      <StateBlock title="Sáng — comfortable" theme="light">
        <Sample />
      </StateBlock>
      <StateBlock title="Tối — comfortable" theme="dark">
        <Sample />
      </StateBlock>
      <StateBlock title="Sáng — compact" density="compact">
        <Sample />
      </StateBlock>
    </div>
  ),
};
