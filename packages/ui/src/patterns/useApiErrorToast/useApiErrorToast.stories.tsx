import type { Meta, StoryObj } from "@storybook/nextjs-vite";

import type { UiApiFailure } from "../../lib/api-failure";
import { Button } from "../../primitives/Button/Button";
import { ToastProvider } from "../../primitives/Toast/Toast";
import { useApiErrorToast } from "./useApiErrorToast";

const LABELS = { close: "Đóng", errorTitle: "Có lỗi xảy ra" };

const FAILURES = {
  withCode: {
    status: 409,
    code: "eCommerce:Inventory:4091",
    message: "Không lưu được phiếu xuất kho.",
    fieldErrors: {},
    formErrors: [],
  },
  noCode: {
    status: 500,
    code: null,
    message: "Máy chủ đang bận, vui lòng thử lại.",
    fieldErrors: {},
    formErrors: [],
  },
  fieldOnly: {
    status: 422,
    code: null,
    message: "",
    fieldErrors: { code: "Mã là bắt buộc", quantity: "Số lượng phải lớn hơn 0" },
    formErrors: [],
  },
  fieldWithSummary: {
    status: 422,
    code: null,
    message: "",
    fieldErrors: { code: "Mã là bắt buộc" },
    formErrors: ["Có 2 trường cần kiểm tra lại."],
  },
} satisfies Record<string, UiApiFailure>;

function Demo({ modes }: { modes: (keyof typeof FAILURES)[] }) {
  const show = useApiErrorToast(LABELS);

  return (
    <div style={{ display: "flex", flexWrap: "wrap", gap: "var(--space-2)" }}>
      {modes.map((mode) => (
        <Button
          key={mode}
          type="button"
          variant={mode === "fieldOnly" ? "secondary" : "danger"}
          onClick={() => show(FAILURES[mode], { toastId: mode })}
        >
          {mode === "fieldOnly"
            ? "Chỉ lỗi field (không toast)"
            : mode === "fieldWithSummary"
              ? "Lỗi field + tóm tắt"
              : mode === "withCode"
                ? "Lỗi có mã"
                : "Lỗi không mã"}
        </Button>
      ))}
    </div>
  );
}

const meta = {
  title: "Patterns/useApiErrorToast",
  parameters: { layout: "centered" },
} satisfies Meta;

export default meta;

type Story = StoryObj<typeof meta>;

export const Default: Story = {
  render: () => (
    <ToastProvider>
      <Demo modes={["withCode"]} />
    </ToastProvider>
  ),
};

export const AllStates: Story = {
  name: "AllStates",
  render: () => (
    <ToastProvider>
      <Demo modes={["withCode", "noCode", "fieldWithSummary", "fieldOnly"]} />
    </ToastProvider>
  ),
};
