import { useState, type ReactNode } from "react";
import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import { FilterBar, type FilterBarLabels, type SavedFilter } from "./FilterBar";
import { Input } from "../../primitives/Input/Input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "../../primitives/Select/Select";
import type { UiStorage } from "../../lib/storage";

const labels: FilterBarLabels = {
  submit: "Lọc",
  reset: "Xoá lọc",
  savedTitle: "Lưu bộ lọc",
  saveCurrent: "Lưu bộ lọc hiện tại",
  savedHeading: "Bộ lọc đã lưu",
  applySaved: (name) => `Áp dụng «${name}»`,
  deleteSaved: (name) => `Xoá «${name}»`,
  appliedCount: (count) => `${count} điều kiện`,
  dialogTitle: "Lưu bộ lọc",
  dialogDescription: "Đặt tên để dùng lại bộ lọc này lần sau.",
  nameLabel: "Tên bộ lọc",
  namePlaceholder: "Ví dụ: Hàng sắp hết",
  confirm: "Lưu",
  cancel: "Huỷ",
  close: "Đóng",
  storageNote: "Bộ lọc chỉ lưu trên máy này.",
  overwriteTitle: "Ghi đè bộ lọc?",
  overwriteDescription: (name) => `Đã có bộ lọc «${name}». Ghi đè bằng bộ lọc hiện tại?`,
  deleteTitle: "Xoá bộ lọc?",
  deleteDescription: (name) => `Bộ lọc «${name}» sẽ bị xoá khỏi máy này.`,
};

const memory = (): UiStorage => {
  const map = new Map<string, string>();
  return {
    getItem: (key) => map.get(key) ?? null,
    setItem: (key, value) => {
      map.set(key, value);
    },
  };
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

function Fields() {
  return (
    <>
      <Input name="q" aria-label="Tìm kiếm" placeholder="Tìm theo mã, tên hàng" />
      <Select name="status" defaultValue="all">
        <SelectTrigger aria-label="Trạng thái" style={{ width: 180 }}>
          <SelectValue />
        </SelectTrigger>
        <SelectContent>
          <SelectItem value="all">Tất cả</SelectItem>
          <SelectItem value="active">Đang bán</SelectItem>
          <SelectItem value="stopped">Ngừng bán</SelectItem>
        </SelectContent>
      </Select>
    </>
  );
}

function InteractiveFilterBar({
  initialSaved = [],
}: {
  initialSaved?: SavedFilter[];
}) {
  const [applied, setApplied] = useState(0);
  const [saved, setSaved] = useState<SavedFilter[]>(initialSaved);
  const [storage] = useState(memory);

  return (
    <FilterBar
      labels={labels}
      appliedCount={applied}
      resultText={
        <span style={{ fontVariantNumeric: "tabular-nums" }}>1–20 / 158</span>
      }
      storageKey="nh:filters:v2:demo:story"
      storage={storage}
      savedFilters={saved}
      onSubmit={() => setApplied((count) => count || 1)}
      onReset={() => setApplied(0)}
      onSaveFilter={(name, filters) => {
        setSaved((list) => [
          ...list.filter((entry) => entry.name !== name),
          { id: `story-${name}`, name, filters },
        ]);
      }}
      onDeleteSaved={(id) =>
        setSaved((list) => list.filter((entry) => entry.id !== id))
      }
      onApplySaved={() => setApplied(1)}
    >
      <Fields />
    </FilterBar>
  );
}

const meta = {
  title: "Patterns/FilterBar",
  component: FilterBar,
  parameters: { layout: "fullscreen" },
  args: { labels },
} satisfies Meta<typeof FilterBar>;

export default meta;

type Story = StoryObj<typeof meta>;

export const MacDinh: Story = {
  name: "Mặc định (sáng)",
  render: () => <InteractiveFilterBar />,
};

export const Toi: Story = {
  name: "Tối",
  globals: { theme: "Tối" },
  render: () => (
    <Section title="Theme tối" theme="dark">
      <InteractiveFilterBar />
    </Section>
  ),
};

export const Compact: Story = {
  name: "Compact",
  globals: { density: "compact" },
  render: () => (
    <Section title="Mật độ compact" density="compact">
      <InteractiveFilterBar />
    </Section>
  ),
};

export const AllStates: Story = {
  name: "AllStates",
  render: () => (
    <>
      <Section title="Sáng — chưa lọc" theme="light">
        <FilterBar labels={labels}>
          <Fields />
        </FilterBar>
      </Section>
      <Section title="Sáng — đang áp 3 điều kiện" theme="light">
        <FilterBar labels={labels} appliedCount={3} resultText="1–20 / 158">
          <Fields />
        </FilterBar>
      </Section>
      <Section title="Tối — comfortable" theme="dark">
        <InteractiveFilterBar
          initialSaved={[
            { id: "f1", name: "Hàng sắp hết", filters: { status: "active" } },
          ]}
        />
      </Section>
      <Section title="Sáng — compact" theme="light" density="compact">
        <InteractiveFilterBar />
      </Section>
      <Section title="Tối — compact" theme="dark" density="compact">
        <InteractiveFilterBar />
      </Section>
    </>
  ),
};

export const DaLuu: Story = {
  name: "Có bộ lọc đã lưu",
  render: () => (
    <InteractiveFilterBar
      initialSaved={[
        { id: "f1", name: "Hàng sắp hết", filters: { status: "active" } },
        { id: "f2", name: "Ngừng bán", filters: { status: "stopped" } },
      ]}
    />
  ),
};

export const Disabled: Story = {
  name: "Đang tải",
  render: () => (
    <FilterBar labels={labels} appliedCount={2} disabled>
      <Fields />
    </FilterBar>
  ),
};

export const FormFallback: Story = {
  name: "Form không JS",
  render: () => (
    <FilterBar
      labels={labels}
      asForm
      action="/products"
      method="get"
    >
      <Fields />
    </FilterBar>
  ),
};
