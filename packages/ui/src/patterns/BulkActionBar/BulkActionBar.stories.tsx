import { useState, type ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { Button } from "../../primitives/Button/Button";
import {
  BulkActionBar,
  type BulkAction,
  type BulkActionBarLabels,
} from "./BulkActionBar";

const labels: BulkActionBarLabels = {
  selected: (count) => `Đã chọn ${count}`,
  selectedRegion: "Thao tác hàng loạt",
  clear: "Bỏ chọn",
  running: "Đang xử lý…",
  success: (count) => `${count} thành công`,
  skipped: (count) => `${count} bỏ qua`,
  failed: (count) => `${count} lỗi`,
  actionsMenu: "Thao tác",
};

function actions(onRun: () => void = () => {}): BulkAction[] {
  return [
    { key: "approve", label: "Duyệt", onSelect: onRun },
    { key: "email", label: "Gửi email", onSelect: onRun },
    {
      key: "delete",
      label: "Xoá",
      tone: "danger",
      confirm: {
        title: "Xoá hàng loạt?",
        description: "Các dòng đã chọn sẽ bị xoá khỏi danh sách.",
        confirm: "Xoá",
        cancel: "Huỷ",
      },
      onSelect: onRun,
    },
  ];
}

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

function Playground({ initialCount = 24 }: { initialCount?: number }) {
  const [count, setCount] = useState(initialCount);
  const [running, setRunning] = useState(false);

  const run = () => {
    setRunning(true);
    window.setTimeout(() => setRunning(false), 900);
  };

  return (
    <div style={{ display: "grid", gap: "var(--space-3)" }}>
      <div style={{ display: "flex", gap: "var(--space-2)" }}>
        <Button variant="secondary" onClick={() => setCount(24)}>
          Chọn 24 dòng
        </Button>
        <Button variant="secondary" onClick={() => setCount(0)}>
          Bỏ chọn hết
        </Button>
      </div>
      <BulkActionBar
        selectedCount={count}
        onClear={() => setCount(0)}
        actions={actions(run)}
        running={running}
        labels={labels}
      />
      {count === 0 ? (
        <p
          style={{
            margin: 0,
            fontFamily: "var(--font)",
            fontSize: "var(--font-size-sm)",
            color: "var(--text-muted-strong)",
          }}
        >
          Chưa chọn dòng nào — thanh hành động không chiếm chỗ.
        </p>
      ) : null}
    </div>
  );
}

const meta = {
  title: "Patterns/BulkActionBar",
  component: BulkActionBar,
  parameters: { layout: "fullscreen" },
  args: {
    selectedCount: 24,
    onClear: () => {},
    actions: actions(),
    labels,
  },
} satisfies Meta<typeof BulkActionBar>;

export default meta;

type Story = StoryObj<typeof meta>;

export const MacDinh: Story = {
  name: "Mặc định (sáng)",
  render: () => (
    <Section title="Hành động hàng loạt">
      <Playground />
    </Section>
  ),
};

export const Toi: Story = {
  name: "Tối",
  globals: { theme: "Tối" },
  render: () => (
    <Section title="Theme tối" theme="dark">
      <Playground />
    </Section>
  ),
};

export const Compact: Story = {
  name: "Compact",
  globals: { density: "compact" },
  render: () => (
    <Section title="Mật độ compact" density="compact">
      <Playground />
    </Section>
  ),
};

export const Running: Story = {
  name: "Running",
  render: () => (
    <Section title="Đang xử lý">
      <BulkActionBar
        selectedCount={24}
        onClear={() => {}}
        actions={actions()}
        running
        labels={labels}
      />
    </Section>
  ),
};

export const Result: Story = {
  name: "Result",
  render: () => (
    <Section title="Kết quả 3 nhóm tách bạch">
      <BulkActionBar
        selectedCount={24}
        onClear={() => {}}
        actions={actions()}
        result={{
          success: 18,
          skipped: 4,
          failed: 2,
          details: (
            <ul style={{ margin: 0, paddingLeft: "var(--space-4)" }}>
              <li>SKU-0021 — không đúng trạng thái</li>
              <li>SKU-0088 — lỗi máy chủ</li>
            </ul>
          ),
        }}
        labels={labels}
      />
    </Section>
  ),
};

export const AllStates: Story = {
  name: "AllStates",
  render: () => (
    <div style={{ padding: "var(--space-4)" }}>
      <Section title="Mặc định">
        <Playground />
      </Section>
      <Section title="Đang xử lý">
        <BulkActionBar
          selectedCount={24}
          onClear={() => {}}
          actions={actions()}
          running
          labels={labels}
        />
      </Section>
      <Section title="Kết quả">
        <BulkActionBar
          selectedCount={24}
          onClear={() => {}}
          actions={actions()}
          result={{ success: 18, skipped: 4, failed: 2 }}
          labels={labels}
        />
      </Section>
    </div>
  ),
};
