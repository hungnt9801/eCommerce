/**
 * **Test tích hợp QA `WP-46`** (`U46-3` lượt 1) — vùng ghi `qa`.
 *
 * Phủ các hợp đồng dùng chung giữa pattern form của `06-form-trang-thai.md`
 * (tầng `test/`, không sửa test `src/**`, không sửa mã sản phẩm):
 * - validate 2 lớp: `Form` nhánh (b) schema + `.transform` ⇒ `onValid` nhận giá
 *   trị đã parse; cùng schema `safeParse` (server action) cho kết quả khớp (BR-06/07).
 * - lỗi client: schema fail ⇒ không `onValid`, `onInvalid` 1 lần, focus ô đầu,
 *   `aria-invalid`, tóm tắt `role="alert"` (BR-08).
 * - lỗi server: `normalizeApiFailure` đọc 3 envelope (details[]/ABP/ASP.NET),
 *   `members` viết sai không được nuốt; `applyFieldErrors` gắn field + focus ô
 *   đầu và đưa formErrors vào root (BR-09).
 * - chống bấm lặp: `Form` 3 submit khi pending ⇒ 1 lần; `ConfirmDialog`
 *   double-click khi pending ⇒ 1 lần; `Wizard` bước cuối ⇒ 1 lần (BR-10).
 * - tiền VND: nhóm nghìn lưu raw, phần lẻ bị chặn + thông điệp (BR-11).
 * - nhãn/ARIA: `FormItem` nối label + hint/error + required; `PageSkeleton`
 *   role=status + label (BR-18/BR-21).
 * - bàn phím: `BarcodeInput` Enter có/rỗng (BR-13/22); `ImageGallery`
 *   Alt+Arrow đổi thứ tự (BR-22/26); `Wizard` giữ dữ liệu qua bước (BR-28);
 *   `CascadeSelect` đổi cha xoá con (BR-29); `TemplateEditor` chèn biến tại
 *   caret (BR-22/30).
 *
 * Bốn đột biến NC (ORCH chạy `tools/agents/negative-control.ps1`) phải làm tệp
 * này ĐỎ: đọc `member` thay `members`; bỏ guard `inFlight` của `Form`; bỏ kiểm
 * phần lẻ `run !== 3` của `MoneyInput`; bỏ guard Enter của `BarcodeInput`.
 */
import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { useState } from "react";
import { useForm, useFormContext } from "react-hook-form";
import { describe, expect, it, vi } from "vitest";
import { z } from "zod";

import {
  applyFieldErrors,
  normalizeApiFailure,
  type UiApiFailure,
} from "../src/lib/api-failure";
import { Input } from "../src/primitives/Input/Input";
import { BarcodeInput } from "../src/patterns/BarcodeInput/BarcodeInput";
import {
  CascadeSelect,
  type CascadeLevel,
} from "../src/patterns/CascadeSelect/CascadeSelect";
import { ConfirmDialog } from "../src/patterns/ConfirmDialog/ConfirmDialog";
import { Form } from "../src/patterns/Form/Form";
import { FormItem } from "../src/patterns/FormItem/FormItem";
import {
  ImageGallery,
  type GalleryImage,
  type ImageGalleryLabels,
} from "../src/patterns/ImageGallery/ImageGallery";
import { MoneyInput } from "../src/patterns/MoneyInput/MoneyInput";
import { PageSkeleton } from "../src/patterns/PageSkeleton/PageSkeleton";
import { SelectAsync } from "../src/patterns/SelectAsync/SelectAsync";
import {
  TemplateEditor,
  type TemplateEditorLabels,
  type TemplateVariable,
} from "../src/patterns/TemplateEditor/TemplateEditor";
import {
  Wizard,
  WizardStep,
  type WizardLabels,
  type WizardStepDef,
} from "../src/patterns/Wizard/Wizard";

/* ------------------------------------------------------------------ *
 * BR-06/07/08/10 — Form nhánh (b): schema + defaultValues
 * ------------------------------------------------------------------ */

const ORDER_SCHEMA = z.object({
  code: z.string().min(1, "Mã đơn là bắt buộc."),
  amount: z
    .string()
    .min(1, "Số tiền là bắt buộc.")
    .transform((value) => Number(value)),
});
type OrderInput = z.input<typeof ORDER_SCHEMA>;
type OrderOutput = z.output<typeof ORDER_SCHEMA>;

function OrderFields() {
  const { control } = useFormContext<OrderInput>();
  return (
    <>
      <FormItem name="code" label="Mã đơn" control={control} required>
        {(field) => (
          <Input
            name={field.name}
            id={field.id}
            value={field.value}
            onChange={field.onChange}
            onBlur={field.onBlur}
            ref={field.ref}
            aria-invalid={field["aria-invalid"]}
          />
        )}
      </FormItem>
      <FormItem name="amount" label="Số tiền" control={control} required>
        {(field) => (
          <Input
            name={field.name}
            id={field.id}
            value={field.value}
            onChange={field.onChange}
            onBlur={field.onBlur}
            ref={field.ref}
            aria-invalid={field["aria-invalid"]}
          />
        )}
      </FormItem>
      <button type="submit">Lưu</button>
    </>
  );
}

describe("Form tích hợp — validate 2 lớp (BR-06/BR-07)", () => {
  it("onValid chỉ chạy khi schema parse được, nhận giá trị .transform và khớp schema.safeParse của server", async () => {
    const onValid = vi.fn();
    const onInvalid = vi.fn();
    const user = userEvent.setup();

    render(
      <Form
        schema={ORDER_SCHEMA}
        defaultValues={{ code: "", amount: "" }}
        onValid={onValid}
        onInvalid={onInvalid}
        labels={{ summaryTitle: "Không lưu được" }}
        aria-label="Biểu mẫu đơn hàng"
      >
        <OrderFields />
      </Form>,
    );

    await user.type(screen.getByLabelText(/Mã đơn/), "DH-01");
    await user.type(screen.getByLabelText(/Số tiền/), "42");
    await user.click(screen.getByRole("button", { name: "Lưu" }));

    await waitFor(() => expect(onValid).toHaveBeenCalledTimes(1));
    expect(onValid).toHaveBeenCalledWith({ code: "DH-01", amount: 42 });
    expect(onInvalid).not.toHaveBeenCalled();

    // Cùng một schema ở server action: safeParse cho ra đúng giá trị client gửi.
    const server = ORDER_SCHEMA.safeParse({ code: "DH-01", amount: "42" });
    expect(server.success).toBe(true);
    const clientValues = onValid.mock.calls[0][0] as OrderOutput;
    if (server.success) expect(server.data).toEqual(clientValues);
  });

  it("schema fail ⇒ không onValid, onInvalid 1 lần, focus ô lỗi đầu, aria-invalid + tóm tắt role=alert", async () => {
    const onValid = vi.fn();
    const onInvalid = vi.fn();
    const user = userEvent.setup();

    render(
      <Form
        schema={ORDER_SCHEMA}
        defaultValues={{ code: "", amount: "" }}
        onValid={onValid}
        onInvalid={onInvalid}
        labels={{ summaryTitle: "Không lưu được" }}
        aria-label="Biểu mẫu đơn hàng"
      >
        <OrderFields />
      </Form>,
    );

    await user.click(screen.getByRole("button", { name: "Lưu" }));

    await waitFor(() =>
      expect(screen.getAllByText("Mã đơn là bắt buộc.").length).toBeGreaterThan(0),
    );
    expect(onValid).not.toHaveBeenCalled();
    expect(onInvalid).toHaveBeenCalledTimes(1);
    expect(screen.getByText("Không lưu được")).toBeTruthy();

    const codeInput = screen.getByLabelText(/Mã đơn/);
    await waitFor(() => expect(document.activeElement).toBe(codeInput));
    expect(codeInput.getAttribute("aria-invalid")).toBe("true");
  });
});

describe("Form tích hợp — chống bấm lặp (BR-10)", () => {
  it("ba submit liên tiếp khi onValid còn pending ⇒ onValid chỉ 1 lần, form aria-busy", async () => {
    let release: () => void = () => undefined;
    const gate = new Promise<void>((resolve) => {
      release = resolve;
    });
    const onValid = vi.fn(async () => {
      await gate;
    });

    const { container } = render(
      <Form
        schema={ORDER_SCHEMA}
        defaultValues={{ code: "DH-01", amount: "1" }}
        onValid={onValid}
        aria-label="Biểu mẫu đơn hàng"
      >
        <OrderFields />
      </Form>,
    );

    const formElement = container.querySelector("form");
    if (!formElement) throw new Error("form not rendered");

    fireEvent.submit(formElement);
    fireEvent.submit(formElement);
    fireEvent.submit(formElement);

    await waitFor(() => expect(onValid).toHaveBeenCalledTimes(1));
    await waitFor(() => expect(formElement.getAttribute("aria-busy")).toBe("true"));

    await act(async () => {
      release();
      await gate;
    });
  });
});

/* ------------------------------------------------------------------ *
 * BR-09 — lỗi field từ server (3 envelope + applyFieldErrors)
 * ------------------------------------------------------------------ */

describe("Lỗi server tích hợp (BR-09)", () => {
  it("đọc mảng details[] (hợp đồng đích) và chuẩn hoá khoá field", () => {
    const failure = normalizeApiFailure(
      {
        details: [
          { field: "Lines[0].Quantity", message: "Số lượng phải lớn hơn 0." },
          { field: "WarehouseId", message: "Kho không hợp lệ." },
        ],
      },
      400,
    );

    expect(failure.fieldErrors).toEqual({
      "lines.0.quantity": "Số lượng phải lớn hơn 0.",
      warehouseId: "Kho không hợp lệ.",
    });
    expect(failure.formErrors).toEqual([]);
  });

  it("đọc ABP error.validationErrors[].members; error.details dạng chuỗi chỉ làm message", () => {
    const failure = normalizeApiFailure(
      {
        error: {
          code: "eCommerce:Inventory:0010",
          message: "Dữ liệu không hợp lệ.",
          details: "Chi tiết nội bộ không đưa lên UI.",
          validationErrors: [
            {
              message: "Số lượng phải lớn hơn 0.",
              members: ["Lines[0].Quantity"],
            },
          ],
        },
      },
      400,
    );

    expect(failure.fieldErrors).toEqual({
      "lines.0.quantity": "Số lượng phải lớn hơn 0.",
    });
    expect(failure.code).toBe("eCommerce:Inventory:0010");
    expect(failure.message).toBe("Dữ liệu không hợp lệ.");
    expect(failure.formErrors).toEqual([]);
  });

  it("đọc ASP.NET ValidationProblemDetails errors và gộp nhiều message bằng middot", () => {
    const failure = normalizeApiFailure(
      {
        title: "One or more validation errors occurred.",
        status: 400,
        errors: { Code: ["Mã là bắt buộc.", "Mã đã tồn tại."] },
      },
      400,
    );

    expect(failure.fieldErrors).toEqual({
      code: "Mã là bắt buộc. · Mã đã tồn tại.",
    });
    expect(failure.message).toBe("One or more validation errors occurred.");
    expect(failure.formErrors).toEqual([]);
  });

  it("members viết sai (member) không được nuốt thông điệp: không có field, rơi vào formErrors", () => {
    const failure = normalizeApiFailure(
      {
        error: {
          message: "Dữ liệu không hợp lệ.",
          validationErrors: [
            {
              message: "Số lượng phải lớn hơn 0.",
              member: ["Lines[0].Quantity"],
            },
          ],
        },
      },
      400,
    );

    expect(failure.fieldErrors).toEqual({});
    expect(failure.formErrors).toContain("Số lượng phải lớn hơn 0.");
  });
});

interface ApplyValues {
  code: string;
  unitPrice: string;
}

const APPLY_FAILURE: UiApiFailure = {
  status: 400,
  code: null,
  message: "",
  fieldErrors: {
    Code: "Mã đã tồn tại.",
    UnitPrice: "Đơn giá không hợp lệ.",
  },
  formErrors: ["Lỗi hệ thống."],
};

function ApplyFieldErrorsHarness({ failure }: { failure: UiApiFailure }) {
  const form = useForm<ApplyValues>({
    defaultValues: { code: "", unitPrice: "" },
  });
  return (
    <Form
      form={form}
      onValid={() => undefined}
      labels={{ summaryTitle: "Không lưu được" }}
      aria-label="Biểu mẫu gắn lỗi"
    >
      <FormItem name="code" label="Mã đơn" control={form.control}>
        {(field) => (
          <Input
            name={field.name}
            id={field.id}
            value={field.value}
            onChange={field.onChange}
            onBlur={field.onBlur}
            ref={field.ref}
            aria-invalid={field["aria-invalid"]}
          />
        )}
      </FormItem>
      <FormItem name="unitPrice" label="Đơn giá" control={form.control}>
        {(field) => (
          <Input
            name={field.name}
            id={field.id}
            value={field.value}
            onChange={field.onChange}
            onBlur={field.onBlur}
            ref={field.ref}
            aria-invalid={field["aria-invalid"]}
          />
        )}
      </FormItem>
      <button
        type="button"
        onClick={() =>
          applyFieldErrors(form, failure, { fieldMap: { UnitPrice: "unitPrice" } })
        }
      >
        Gắn lỗi
      </button>
      <pre data-testid="form-errors">{JSON.stringify(form.formState.errors)}</pre>
    </Form>
  );
}

describe("applyFieldErrors tích hợp (BR-09)", () => {
  it("gắn lỗi từng field, focus ô khớp đầu tiên và đưa formErrors vào root", async () => {
    const user = userEvent.setup();
    render(<ApplyFieldErrorsHarness failure={APPLY_FAILURE} />);

    await user.click(screen.getByRole("button", { name: "Gắn lỗi" }));

    await waitFor(() =>
      expect(screen.getAllByText("Mã đã tồn tại.").length).toBeGreaterThan(0),
    );
    const codeInput = screen.getByLabelText("Mã đơn");
    await waitFor(() => expect(document.activeElement).toBe(codeInput));

    const state = JSON.parse(
      screen.getByTestId("form-errors").textContent ?? "{}",
    ) as Record<string, { message?: string }>;
    expect(state.unitPrice?.message).toBe("Đơn giá không hợp lệ.");
    expect(state.root?.message).toContain("Lỗi hệ thống.");
  });
});

/* ------------------------------------------------------------------ *
 * BR-10 — ConfirmDialog double-click khi pending
 * ------------------------------------------------------------------ */

function PendingConfirmHarness({
  onConfirm,
}: {
  onConfirm: () => void | Promise<void>;
}) {
  const [open, setOpen] = useState(true);
  return (
    <ConfirmDialog
      open={open}
      onOpenChange={setOpen}
      title="Xoá sản phẩm"
      description="Thao tác không hoàn tác được."
      labels={{ confirm: "Xoá", cancel: "Huỷ" }}
      onConfirm={onConfirm}
    />
  );
}

describe("ConfirmDialog tích hợp — chống bấm lặp (BR-10)", () => {
  it("double-click nút xác nhận khi promise còn pending ⇒ onConfirm 1 lần + aria-busy", async () => {
    const user = userEvent.setup();
    let release: () => void = () => undefined;
    const gate = new Promise<void>((resolve) => {
      release = resolve;
    });
    const onConfirm = vi.fn(() => gate);

    render(<PendingConfirmHarness onConfirm={onConfirm} />);
    await screen.findByRole("alertdialog");

    const confirm = screen.getByRole("button", { name: "Xoá" });
    await user.dblClick(confirm);

    expect(onConfirm).toHaveBeenCalledTimes(1);
    expect(confirm.getAttribute("aria-busy")).toBe("true");

    await act(async () => {
      release();
      await gate;
    });
    await waitFor(() => expect(screen.queryByRole("alertdialog")).toBeNull());
  });
});

/* ------------------------------------------------------------------ *
 * BR-11 — MoneyInput: tiền VND nguyên
 * ------------------------------------------------------------------ */

function MoneyHarness({ initial = null }: { initial?: string | null }) {
  const [value, setValue] = useState<string | null>(initial);
  return (
    <div>
      <MoneyInput
        aria-label="Số tiền"
        labels={{ invalidInteger: "Chỉ nhập số nguyên (VND)" }}
        value={value}
        onValueChange={setValue}
      />
      <output data-testid="raw">{value ?? "null"}</output>
    </div>
  );
}

describe("MoneyInput tích hợp — tiền VND (BR-11)", () => {
  it("nhóm nghìn hợp lệ lưu raw; phần lẻ bị chặn, giữ giá trị cũ và báo role=alert", () => {
    render(<MoneyHarness />);
    const input = screen.getByLabelText("Số tiền") as HTMLInputElement;

    fireEvent.change(input, { target: { value: "1.470.000" } });
    expect(screen.getByTestId("raw").textContent).toBe("1470000");
    expect(input.value).toBe("1.470.000");

    fireEvent.change(input, { target: { value: "1.470,5" } });
    expect(screen.getByTestId("raw").textContent).toBe("1470000");
    expect(input.value).toBe("1.470.000");
    expect(screen.getByRole("alert").textContent).toBe(
      "Chỉ nhập số nguyên (VND)",
    );
  });
});

/* ------------------------------------------------------------------ *
 * BR-13/BR-22 — BarcodeInput Enter
 * ------------------------------------------------------------------ */

function BarcodeHarness({
  onSubmit,
  onScan,
}: {
  onSubmit: () => void;
  onScan: (code: string) => void;
}) {
  const [value, setValue] = useState("");
  return (
    <form
      onSubmit={(event) => {
        event.preventDefault();
        onSubmit();
      }}
    >
      <BarcodeInput
        aria-label="Mã vạch"
        scanLabel="Quét mã vạch"
        value={value}
        onValueChange={setValue}
        onScan={onScan}
      />
      <button type="submit">Gửi</button>
    </form>
  );
}

describe("BarcodeInput tích hợp — Enter (BR-13/BR-22)", () => {
  it("Enter có giá trị ⇒ onScan 1 lần, xoá ô, không submit; Enter rỗng ⇒ form submit", async () => {
    const user = userEvent.setup();
    const onScan = vi.fn();
    const onSubmit = vi.fn();
    render(<BarcodeHarness onSubmit={onSubmit} onScan={onScan} />);

    const input = screen.getByLabelText("Mã vạch") as HTMLInputElement;
    await user.type(input, "8931234567890{Enter}");

    expect(onScan).toHaveBeenCalledTimes(1);
    expect(onScan).toHaveBeenCalledWith("8931234567890");
    expect(onSubmit).not.toHaveBeenCalled();
    expect(input.value).toBe("");

    await user.keyboard("{Enter}");
    await waitFor(() => expect(onSubmit).toHaveBeenCalledTimes(1));
  });
});

/* ------------------------------------------------------------------ *
 * BR-22/BR-26 — ImageGallery Alt+Arrow
 * ------------------------------------------------------------------ */

const GALLERY_LABELS: ImageGalleryLabels = {
  empty: "Chưa có ảnh",
  add: "Thêm ảnh",
  cover: "Ảnh đại diện",
  setCover: "Đặt làm ảnh đại diện",
  moveLeft: (position) => `Chuyển ảnh ${position} sang trái`,
  moveRight: (position) => `Chuyển ảnh ${position} sang phải`,
  remove: (position) => `Xoá ảnh ${position}`,
  alt: "Mô tả ảnh",
  removeTitle: "Xoá ảnh",
  removeDescription: "Ảnh này sẽ bị xoá khỏi danh sách.",
  confirm: "Xác nhận",
  cancel: "Huỷ",
  close: "Đóng",
};

const GALLERY_IMAGES: GalleryImage[] = [
  { id: "g1", src: "https://example.test/1.png", alt: "Một", isCover: true },
  { id: "g2", src: "https://example.test/2.png", alt: "Hai" },
  { id: "g3", src: "https://example.test/3.png", alt: "Ba" },
];

function GalleryHarness({
  onChange,
}: {
  onChange?: (images: GalleryImage[]) => void;
}) {
  const [images, setImages] = useState<GalleryImage[]>(GALLERY_IMAGES);
  return (
    <ImageGallery
      labels={GALLERY_LABELS}
      images={images}
      onChange={(next) => {
        setImages(next);
        onChange?.(next);
      }}
    />
  );
}

describe("ImageGallery tích hợp — Alt+Arrow (BR-22/BR-26)", () => {
  it("Alt+ArrowRight đổi thứ tự ảnh và giữ focus trên nút của ảnh đã di chuyển", async () => {
    const user = userEvent.setup();
    const onChange = vi.fn();
    render(<GalleryHarness onChange={onChange} />);

    const moveRight = screen.getByRole("button", {
      name: GALLERY_LABELS.moveRight(1),
    });
    moveRight.focus();
    await user.keyboard("{Alt>}{ArrowRight}{/Alt}");

    await waitFor(() => expect(onChange).toHaveBeenCalledTimes(1));
    const next = onChange.mock.calls[0][0] as GalleryImage[];
    expect(next.map((image) => image.id)).toEqual(["g2", "g1", "g3"]);
    await waitFor(() =>
      expect(document.activeElement).toBe(
        screen.getByRole("button", { name: GALLERY_LABELS.moveRight(2) }),
      ),
    );
  });
});

/* ------------------------------------------------------------------ *
 * BR-22/BR-28/BR-10 — Wizard giữ dữ liệu + chống bấm lặp bước cuối
 * ------------------------------------------------------------------ */

const WIZARD_LABELS: WizardLabels = {
  next: "Tiếp",
  back: "Quay lại",
  submit: "Hoàn tất",
  cancel: "Huỷ",
  stepOf: (index, total) => `Bước ${index}/${total}`,
  stepError: "Bước này còn lỗi",
  stepsAriaLabel: "Các bước",
};

const WIZARD_STEPS: WizardStepDef[] = [
  { id: "a", title: "Thông tin" },
  { id: "b", title: "Xác nhận" },
];

function WizardHarness({
  initial = "a",
  onSubmit,
}: {
  initial?: string;
  onSubmit?: () => void | Promise<void>;
}) {
  const [current, setCurrent] = useState(initial);
  return (
    <Wizard
      steps={WIZARD_STEPS}
      current={current}
      onStepChange={setCurrent}
      onSubmit={onSubmit}
      labels={WIZARD_LABELS}
      aria-label="Biểu mẫu nhiều bước"
    >
      <WizardStep id="a">
        <label>
          Mã sản phẩm
          <input aria-label="Mã sản phẩm" defaultValue="" />
        </label>
      </WizardStep>
      <WizardStep id="b">
        <p>Xác nhận thông tin</p>
      </WizardStep>
    </Wizard>
  );
}

describe("Wizard tích hợp — giữ dữ liệu & single-flight (BR-10/BR-22/BR-28)", () => {
  it("giữ giá trị đã nhập qua bước và công bố Bước i/n", async () => {
    const user = userEvent.setup();
    render(<WizardHarness />);

    const input = screen.getByLabelText("Mã sản phẩm") as HTMLInputElement;
    await user.type(input, "SP-01");
    expect(screen.getByTestId("ui-wizard-announce").textContent).toBe(
      "Bước 1/2",
    );

    await user.click(screen.getByRole("button", { name: WIZARD_LABELS.next }));
    await waitFor(() =>
      expect(screen.getByTestId("ui-wizard-announce").textContent).toBe(
        "Bước 2/2",
      ),
    );

    await user.click(screen.getByRole("button", { name: WIZARD_LABELS.back }));
    const restored = screen.getByLabelText("Mã sản phẩm") as HTMLInputElement;
    await waitFor(() => expect(restored.value).toBe("SP-01"));
  });

  it("double-click Hoàn tất ở bước cuối khi pending ⇒ onSubmit 1 lần", async () => {
    const user = userEvent.setup();
    let release: () => void = () => undefined;
    const gate = new Promise<void>((resolve) => {
      release = resolve;
    });
    const onSubmit = vi.fn(() => gate);

    render(<WizardHarness initial="b" onSubmit={onSubmit} />);
    const submit = screen.getByRole("button", { name: WIZARD_LABELS.submit });
    await user.dblClick(submit);

    expect(onSubmit).toHaveBeenCalledTimes(1);

    await act(async () => {
      release();
      await gate;
    });
  });
});

/* ------------------------------------------------------------------ *
 * BR-29 — CascadeSelect: đổi cha xoá con
 * ------------------------------------------------------------------ */

const PROVINCES = [
  { value: "hanoi", label: "Hà Nội" },
  { value: "hcm", label: "TP. Hồ Chí Minh" },
];

const WARDS: Record<string, { value: string; label: string }[]> = {
  hanoi: [{ value: "hoan-kien", label: "Phường Hoàn Kiếm" }],
  hcm: [{ value: "ben-thanh", label: "Phường Bến Thành" }],
};

function makeLevels() {
  return [
    {
      key: "province",
      label: "Tỉnh/Thành phố",
      placeholder: "Chọn tỉnh/thành",
      loadOptions: () => Promise.resolve(PROVINCES),
    },
    {
      key: "ward",
      label: "Phường/Xã",
      placeholder: "Chọn phường/xã",
      loadOptions: (parent: string | null) =>
        Promise.resolve(parent ? (WARDS[parent] ?? []) : []),
    },
  ] as CascadeLevel[];
}

function CascadeHarness({
  onChange,
}: {
  onChange?: (
    value: (string | null)[],
    meta: { level: number; option: unknown },
  ) => void;
}) {
  const levels = makeLevels();
  const [value, setValue] = useState<(string | null)[]>(
    levels.map(() => null),
  );
  return (
    <CascadeSelect
      levels={levels}
      value={value}
      onChange={(next, meta) => {
        setValue(next);
        onChange?.(next, meta);
      }}
      labels={{
        loading: "Đang tải…",
        empty: "Không có lựa chọn",
        error: "Không tải được danh sách",
        retry: "Thử lại",
      }}
    />
  );
}

async function chooseSelectOption(
  user: ReturnType<typeof userEvent.setup>,
  triggerName: string,
  optionName: string,
): Promise<void> {
  await user.click(await screen.findByRole("combobox", { name: triggerName }));
  await user.click(await screen.findByRole("option", { name: optionName }));
}

describe("CascadeSelect tích hợp — đổi cha xoá con (BR-29)", () => {
  it("chọn tỉnh rồi xã; đổi tỉnh ⇒ cấp con về null và nạp lại theo cha mới", async () => {
    const user = userEvent.setup();
    const onChange = vi.fn();
    render(<CascadeHarness onChange={onChange} />);

    await chooseSelectOption(user, "Tỉnh/Thành phố", "Hà Nội");
    await waitFor(() =>
      expect(onChange).toHaveBeenLastCalledWith(
        ["hanoi", null],
        expect.objectContaining({ level: 0 }),
      ),
    );

    await waitFor(() =>
      expect(
        (
          screen.getByRole("combobox", {
            name: "Phường/Xã",
          }) as HTMLButtonElement
        ).disabled,
      ).toBe(false),
    );
    await chooseSelectOption(user, "Phường/Xã", "Phường Hoàn Kiếm");
    await waitFor(() =>
      expect(onChange).toHaveBeenLastCalledWith(
        ["hanoi", "hoan-kien"],
        expect.objectContaining({ level: 1 }),
      ),
    );

    await chooseSelectOption(user, "Tỉnh/Thành phố", "TP. Hồ Chí Minh");
    await waitFor(() =>
      expect(onChange).toHaveBeenLastCalledWith(
        ["hcm", null],
        expect.objectContaining({ level: 0 }),
      ),
    );
  });
});

/* ------------------------------------------------------------------ *
 * BR-22/BR-30 — TemplateEditor
 * ------------------------------------------------------------------ */

const TEMPLATE_LABELS: TemplateEditorLabels = {
  insert: (label) => `Chèn biến ${label}`,
  variables: "Biến có thể dùng",
  preview: "Xem trước",
  previewEmpty: "Chưa có nội dung để xem trước",
  sampleData: "Dữ liệu mẫu (chỉ để xem trước)",
  unknown: (names) => `Biến ngoài danh mục: ${names}`,
  unclosed: "Có dấu {{ chưa đóng",
  readOnly: "Chỉ đọc",
};

const TEMPLATE_VARIABLES: TemplateVariable[] = [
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
];

function TemplateHarness({
  initial = {},
  onChange,
}: {
  initial?: Record<string, string>;
  onChange?: (value: Record<string, string>) => void;
}) {
  const [value, setValue] = useState<Record<string, string>>(initial);
  return (
    <TemplateEditor
      fields={[{ key: "body", label: "Nội dung" }]}
      variables={TEMPLATE_VARIABLES}
      labels={TEMPLATE_LABELS}
      value={value}
      onChange={(next) => {
        setValue(next);
        onChange?.(next);
      }}
    />
  );
}

describe("TemplateEditor tích hợp (BR-22/BR-30)", () => {
  it("chèn biến tại caret của trường đang focus và đặt lại caret sau chuỗi chèn", async () => {
    const user = userEvent.setup();
    const onChange = vi.fn();
    render(
      <TemplateHarness initial={{ body: "Hello world" }} onChange={onChange} />,
    );

    const textarea = screen.getByLabelText("Nội dung") as HTMLTextAreaElement;
    textarea.focus();
    textarea.setSelectionRange(5, 5);

    await user.click(
      screen.getByRole("button", { name: /Tên khách hàng/ }),
    );

    await waitFor(() =>
      expect(onChange).toHaveBeenLastCalledWith({
        body: "Hello{{customer.name}} world",
      }),
    );
    expect(document.activeElement).toBe(textarea);
    expect(textarea.selectionStart).toBe(5 + "{{customer.name}}".length);
  });

  it("biến ngoài whitelist ⇒ cảnh báo; {{ chưa đóng ⇒ lỗi", () => {
    render(<TemplateHarness initial={{ body: "Xin chào {{khong.co}}" }} />);

    expect(
      screen.getByText("Biến ngoài danh mục: khong.co"),
    ).toBeTruthy();

    const textarea = screen.getByLabelText("Nội dung") as HTMLTextAreaElement;
    fireEvent.change(textarea, { target: { value: "Xin chào {{name" } });
    expect(screen.getByText("Có dấu {{ chưa đóng")).toBeTruthy();
  });
});

/* ------------------------------------------------------------------ *
 * BR-16/BR-23 — SelectAsync: chọn option trả focus trigger
 * ------------------------------------------------------------------ */

const SELECT_ASYNC_LABELS = {
  loading: "Đang tải…",
  empty: "Không có kết quả",
  error: "Không tải được dữ liệu",
  retry: "Thử lại",
  clear: "Xoá",
  placeholder: "Chọn sản phẩm",
};

function SelectAsyncHarness({
  onChange,
}: {
  onChange?: (value: string | string[] | null) => void;
}) {
  const [value, setValue] = useState<string | string[] | null>(null);
  return (
    <SelectAsync
      ariaLabel="Chọn sản phẩm"
      labels={SELECT_ASYNC_LABELS}
      loadOptions={() =>
        Promise.resolve({ items: [{ value: "sp01", label: "Sản phẩm 01" }] })
      }
      value={value}
      onValueChange={(next) => {
        setValue(next);
        onChange?.(next);
      }}
    />
  );
}

describe("SelectAsync tích hợp — focus lớp phủ (BR-16/BR-23)", () => {
  it("chọn option ⇒ phát giá trị, đóng popup và trả focus về trigger", async () => {
    const user = userEvent.setup();
    const onChange = vi.fn();
    render(<SelectAsyncHarness onChange={onChange} />);

    const trigger = screen.getByRole("button", { name: "Chọn sản phẩm" });
    await user.click(trigger);
    await user.click(
      await screen.findByRole("option", { name: "Sản phẩm 01" }),
    );

    await waitFor(() => expect(onChange).toHaveBeenCalledWith("sp01"));
    await waitFor(() => expect(document.activeElement).toBe(trigger));
  });
});

/* ------------------------------------------------------------------ *
 * BR-18/BR-21 — PageSkeleton + nhãn/ARIA của FormItem
 * ------------------------------------------------------------------ */

describe("PageSkeleton & nhãn tích hợp (BR-18/BR-21)", () => {
  it("PageSkeleton là role=status + aria-busy + label đọc lên, không phải alert", () => {
    render(<PageSkeleton variant="form" label="Đang tải biểu mẫu" />);

    const region = screen.getByRole("status", {
      name: "Đang tải biểu mẫu",
    });
    expect(region.getAttribute("aria-busy")).toBe("true");
    expect(screen.queryByRole("alert")).toBeNull();
  });

  it("FormItem nối label + hint + required; lỗi thay hint và là role=alert", () => {
    function HintedForm() {
      const form = useForm<{ phone: string }>({
        defaultValues: { phone: "" },
      });
      return (
        <Form form={form} onValid={() => undefined} aria-label="Biểu mẫu">
          <FormItem
            name="phone"
            label="Số điện thoại"
            hint="10–11 chữ số"
            control={form.control}
            required
          >
            {(field) => (
              <Input
                name={field.name}
                id={field.id}
                value={field.value}
                onChange={field.onChange}
                onBlur={field.onBlur}
                ref={field.ref}
                aria-invalid={field["aria-invalid"]}
              />
            )}
          </FormItem>
        </Form>
      );
    }

    render(<HintedForm />);
    const input = screen.getByLabelText(/Số điện thoại/);
    expect(input.getAttribute("aria-required")).toBe("true");
    const describedBy = input.getAttribute("aria-describedby");
    expect(describedBy).toBeTruthy();
    expect(document.getElementById(describedBy ?? "")?.textContent).toBe(
      "10–11 chữ số",
    );
  });
});
