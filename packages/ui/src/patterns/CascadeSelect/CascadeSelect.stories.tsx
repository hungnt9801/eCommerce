import type { Meta, StoryObj } from "@storybook/nextjs-vite";
import { useState } from "react";

import {
  CascadeSelect,
  type CascadeLevel,
  type CascadeOption,
  type CascadeSelectLabels,
} from "./CascadeSelect";

const LABELS: CascadeSelectLabels = {
  loading: "Đang tải…",
  empty: "Không có lựa chọn",
  error: "Không tải được danh sách",
  retry: "Thử lại",
  clear: "Xoá",
  searchPlaceholder: "Tìm phường/xã",
};

const PROVINCES: CascadeOption[] = [
  { value: "hanoi", label: "Hà Nội" },
  { value: "hcm", label: "TP. Hồ Chí Minh" },
];

const WARDS: Record<string, CascadeOption[]> = {
  hanoi: [
    { value: "hoan-kien", label: "Phường Hoàn Kiếm" },
    { value: "cua-nam", label: "Phường Cửa Nam" },
  ],
  hcm: [
    { value: "ben-thanh", label: "Phường Bến Thành" },
    { value: "tan-dinh", label: "Phường Tân Định" },
  ],
};

async function loadProvinces(): Promise<CascadeOption[]> {
  return PROVINCES;
}

async function loadWards(parent: string | null): Promise<CascadeOption[]> {
  return parent ? (WARDS[parent] ?? []) : [];
}

const DEFAULT_LEVELS: CascadeLevel[] = [
  {
    key: "province",
    label: "Tỉnh/Thành phố",
    placeholder: "Chọn tỉnh/thành",
    loadOptions: loadProvinces,
  },
  {
    key: "ward",
    label: "Phường/Xã",
    placeholder: "Chọn phường/xã",
    searchable: true,
    loadOptions: loadWards,
  },
];

const NEVER_LEVELS: CascadeLevel[] = [
  {
    key: "province",
    label: "Tỉnh/Thành phố",
    placeholder: "Chọn tỉnh/thành",
    loadOptions: () => new Promise<CascadeOption[]>(() => undefined),
  },
  {
    key: "ward",
    label: "Phường/Xã",
    placeholder: "Chọn phường/xã",
    loadOptions: loadWards,
  },
];

const ERROR_LEVELS: CascadeLevel[] = [
  {
    key: "province",
    label: "Tỉnh/Thành phố",
    placeholder: "Chọn tỉnh/thành",
    loadOptions: () => Promise.reject(new globalThis.Error("demo")),
  },
  {
    key: "ward",
    label: "Phường/Xã",
    placeholder: "Chọn phường/xã",
    loadOptions: loadWards,
  },
];

const EMPTY_LEVELS: CascadeLevel[] = [
  {
    key: "province",
    label: "Tỉnh/Thành phố",
    placeholder: "Chọn tỉnh/thành",
    loadOptions: loadProvinces,
  },
  {
    key: "ward",
    label: "Phường/Xã",
    placeholder: "Chọn phường/xã",
    loadOptions: () => Promise.resolve([]),
  },
];

function Harness({ levels }: { levels: CascadeLevel[] }) {
  const [value, setValue] = useState<(string | null)[]>(() =>
    levels.map(() => null)
  );
  return (
    <div style={{ width: 720 }}>
      <CascadeSelect
        levels={levels}
        value={value}
        onChange={setValue}
        labels={LABELS}
        required
      />
    </div>
  );
}

const meta = {
  title: "Patterns/CascadeSelect",
  parameters: { layout: "centered" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  render: () => <Harness levels={DEFAULT_LEVELS} />,
};

export const Loading: Story = {
  render: () => <Harness levels={NEVER_LEVELS} />,
};

export const EmptyChild: Story = {
  render: () => <Harness levels={EMPTY_LEVELS} />,
};

export const Error: Story = {
  render: () => <Harness levels={ERROR_LEVELS} />,
};
