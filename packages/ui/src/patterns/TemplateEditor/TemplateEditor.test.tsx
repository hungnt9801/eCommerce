import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { useState } from "react";
import { describe, expect, it, vi } from "vitest";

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

const FIELDS: TemplateField[] = [{ key: "body", label: "Nội dung" }];

const VARIABLES: TemplateVariable[] = [
  {
    name: "customer.name",
    label: "Tên khách hàng",
    group: "Khách hàng",
    required: true,
    sample: "An",
  },
  {
    name: "order.code",
    label: "Mã đơn hàng",
    group: "Đơn hàng",
    sample: "DH-001",
  },
  { name: "shop.name", label: "Tên cửa hàng" },
];

type HarnessProps = Partial<
  Omit<
    TemplateEditorProps,
    "value" | "onChange" | "labels" | "fields" | "variables"
  >
> & {
  initial?: Record<string, string>;
  fields?: TemplateField[];
  variables?: TemplateVariable[];
  onChange?: (value: Record<string, string>) => void;
};

function Harness({ initial = {}, onChange, ...rest }: HarnessProps) {
  const [value, setValue] = useState<Record<string, string>>(initial);
  return (
    <TemplateEditor
      fields={FIELDS}
      variables={VARIABLES}
      labels={LABELS}
      {...rest}
      value={value}
      onChange={(next) => {
        setValue(next);
        onChange?.(next);
      }}
    />
  );
}

function previewText(container: HTMLElement): string {
  return (
    container.querySelector(".ui-template-editor__preview-text")?.textContent ??
    ""
  );
}

describe("TemplateEditor", () => {
  it("inserts a variable at the caret of the focused field and restores it", async () => {
    const onChange = vi.fn();
    const user = userEvent.setup();
    const { container } = render(
      <Harness initial={{ body: "Hello world" }} onChange={onChange} />
    );

    const textarea = screen.getByLabelText("Nội dung") as HTMLTextAreaElement;
    textarea.focus();
    textarea.setSelectionRange(5, 5);

    await user.click(
      screen.getByRole("button", { name: "Chèn biến Tên khách hàng" })
    );

    await waitFor(() =>
      expect(onChange).toHaveBeenLastCalledWith({
        body: "Hello{{customer.name}} world",
      })
    );
    expect(document.activeElement).toBe(textarea);
    expect(textarea.selectionStart).toBe(5 + "{{customer.name}}".length);
    expect(previewText(container)).toBe("HelloAn world");
  });

  it("falls back to the first field when no field was focused", async () => {
    const onChange = vi.fn();
    const user = userEvent.setup();
    render(<Harness onChange={onChange} />);

    const textarea = screen.getByLabelText("Nội dung") as HTMLTextAreaElement;
    await user.click(
      screen.getByRole("button", { name: "Chèn biến Mã đơn hàng" })
    );

    await waitFor(() =>
      expect(onChange).toHaveBeenLastCalledWith({ body: "{{order.code}}" })
    );
    expect(document.activeElement).toBe(textarea);
    expect(textarea.selectionStart).toBe("{{order.code}}".length);
  });

  it("warns about unknown variables and reports invalid", async () => {
    const onValidityChange = vi.fn();
    render(
      <Harness
        initial={{ body: "Chào {{bad.one}} và {{bad.two}}" }}
        onValidityChange={onValidityChange}
      />
    );

    expect(
      screen.getByText("Biến ngoài danh mục: bad.one, bad.two")
    ).toBeTruthy();
    await waitFor(() =>
      expect(onValidityChange).toHaveBeenLastCalledWith({
        valid: false,
        unknown: true,
        unclosed: false,
      })
    );
  });

  it("reports an unclosed placeholder as an error", async () => {
    const onValidityChange = vi.fn();
    const { container } = render(
      <Harness
        initial={{ body: "Chào {{customer.name" }}
        onValidityChange={onValidityChange}
      />
    );

    expect(screen.getByText(LABELS.unclosed)).toBeTruthy();
    await waitFor(() =>
      expect(onValidityChange).toHaveBeenLastCalledWith({
        valid: false,
        unknown: false,
        unclosed: true,
      })
    );
    expect(
      container.querySelector(".ui-template-editor__preview-warn")?.textContent
    ).toBe("{{customer.name");
  });

  it("renders the preview as text and flags unknown tokens", () => {
    const { container } = render(
      <Harness initial={{ body: "Chào {{customer.name}} và {{bad.one}}" }} />
    );

    expect(previewText(container)).toBe("Chào An và {{bad.one}}");
    const warnings = container.querySelectorAll(
      ".ui-template-editor__preview-warn"
    );
    expect(warnings).toHaveLength(1);
    expect(warnings[0]?.textContent).toBe("{{bad.one}}");
    expect(container.querySelector(".ui-template-editor__preview-text")?.innerHTML).not.toContain(
      "<script"
    );
  });

  it("shows sample inputs only for variables used in the content", () => {
    render(<Harness initial={{ body: "Chào {{customer.name}}" }} />);

    expect(screen.getByLabelText("{{customer.name}}")).toBeTruthy();
    expect(screen.queryByLabelText("{{order.code}}")).toBeNull();
    expect(screen.getByText(LABELS.sampleData)).toBeTruthy();
  });

  it("uses the caller renderPreview when provided", async () => {
    render(
      <Harness
        initial={{ body: "{{customer.name}}" }}
        renderPreview={(value) => <span>XEM TRƯỚC {value.body}</span>}
      />
    );

    expect(await screen.findByText("XEM TRƯỚC {{customer.name}}")).toBeTruthy();
  });

  it("hides the insert bar and locks fields when readOnly", () => {
    render(<Harness readOnly initial={{ body: "{{customer.name}}" }} />);

    expect(screen.getByText(LABELS.readOnly)).toBeTruthy();
    expect(screen.queryByRole("button", { name: /Chèn biến/ })).toBeNull();
    expect(
      (screen.getByLabelText("Nội dung") as HTMLTextAreaElement).readOnly
    ).toBe(true);
  });

  it("requires fields, variables and labels at the type level", () => {
    const missingFields = (
      // @ts-expect-error — TemplateEditor.fields is required (BR-37)
      <TemplateEditor
        value={{}}
        onChange={() => undefined}
        variables={VARIABLES}
        labels={LABELS}
      />
    );
    const missingVariables = (
      // @ts-expect-error — TemplateEditor.variables is required (BR-37)
      <TemplateEditor
        fields={FIELDS}
        value={{}}
        onChange={() => undefined}
        labels={LABELS}
      />
    );
    const missingLabels = (
      // @ts-expect-error — TemplateEditor.labels is required (BR-37)
      <TemplateEditor
        fields={FIELDS}
        value={{}}
        onChange={() => undefined}
        variables={VARIABLES}
      />
    );
    expect([missingFields, missingVariables, missingLabels]).toHaveLength(3);
  });

  it("has no axe violations in the light and dark themes", async () => {
    document.documentElement.setAttribute("data-theme", "light");
    const light = render(
      <Harness initial={{ body: "Chào {{customer.name}}" }} />
    );
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    document.documentElement.setAttribute("data-theme", "dark");
    const dark = render(
      <Harness initial={{ body: "Chào {{customer.name}}" }} />
    );
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
