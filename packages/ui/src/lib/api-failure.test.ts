import { act, renderHook } from "@testing-library/react";
import { useForm, type FieldPath } from "react-hook-form";
import { describe, expect, it } from "vitest";

import {
  applyFieldErrors,
  normalizeApiFailure,
  normalizeFieldKey,
} from "./api-failure";

const DETAILS_BODY = {
  type: "https://ecommerce.local/errors/validation",
  title: "Dữ liệu không hợp lệ",
  status: 400,
  code: "eCommerce:Inventory:0010",
  details: [
    { field: "lines[0].quantity", message: "Số lượng phải lớn hơn 0." },
    { field: "warehouseId", message: "Kho không hợp lệ." },
  ],
};

const ABP_BODY = {
  error: {
    code: "eCommerce:Inventory:0010",
    message: "Dữ liệu không hợp lệ.",
    details: "Xem chi tiết ở các trường.",
    validationErrors: [
      {
        message: "Số lượng phải lớn hơn 0.",
        members: ["Lines[0].Quantity"],
      },
      { message: "Kho không hợp lệ.", members: ["WarehouseId"] },
    ],
  },
};

const ASPNET_BODY = {
  title: "One or more validation errors occurred.",
  status: 400,
  errors: { Code: ["Mã là bắt buộc.", "Mã tối đa 20 ký tự."] },
};

describe("normalizeFieldKey", () => {
  it("converts bracket paths and PascalCase segments to point/camel case", () => {
    expect(normalizeFieldKey("Lines[0].Quantity")).toBe("lines.0.quantity");
    expect(normalizeFieldKey("Foo.Bar[0].Baz")).toBe("foo.bar.0.baz");
    expect(normalizeFieldKey("$.code")).toBe("code");
    expect(normalizeFieldKey("unitPrice")).toBe("unitPrice");
  });
});

describe("normalizeApiFailure", () => {
  it("reads the project details[] extension first", () => {
    const failure = normalizeApiFailure(DETAILS_BODY, 400);
    expect(failure.status).toBe(400);
    expect(failure.code).toBe("eCommerce:Inventory:0010");
    expect(failure.message).toBe("Dữ liệu không hợp lệ");
    expect(failure.fieldErrors).toEqual({
      "lines.0.quantity": "Số lượng phải lớn hơn 0.",
      warehouseId: "Kho không hợp lệ.",
    });
    expect(failure.formErrors).toEqual([]);
  });

  it("reads ABP validationErrors members and keeps the summary as message", () => {
    const failure = normalizeApiFailure(ABP_BODY, 400);
    expect(failure.code).toBe("eCommerce:Inventory:0010");
    expect(failure.message).toBe("Dữ liệu không hợp lệ.");
    expect(failure.fieldErrors).toEqual({
      "lines.0.quantity": "Số lượng phải lớn hơn 0.",
      warehouseId: "Kho không hợp lệ.",
    });
    expect(failure.formErrors).toEqual([]);
  });

  it("reads ASP.NET errors and joins several messages with a middot", () => {
    const failure = normalizeApiFailure(ASPNET_BODY, 400);
    expect(failure.message).toBe("One or more validation errors occurred.");
    expect(failure.fieldErrors).toEqual({
      code: "Mã là bắt buộc. · Mã tối đa 20 ký tự.",
    });
  });

  it("joins several messages for the same field from details[]", () => {
    const failure = normalizeApiFailure(
      {
        details: [
          { field: "code", message: "Mã là bắt buộc." },
          { field: "code", message: "Mã tối đa 20 ký tự." },
        ],
      },
      422
    );
    expect(failure.status).toBe(422);
    expect(failure.fieldErrors.code).toBe(
      "Mã là bắt buộc. · Mã tối đa 20 ký tự."
    );
  });

  it("does not silently drop a validation message when members is misspelled", () => {
    const failure = normalizeApiFailure(
      {
        error: {
          validationErrors: [
            { message: "Sai dữ liệu.", member: ["Lines[0].Quantity"] },
          ],
        },
      },
      400
    );
    expect(failure.fieldErrors).toEqual({});
    expect(failure.formErrors).toContain("Sai dữ liệu.");
  });

  it("reads the body regardless of status (403 business errors)", () => {
    const failure = normalizeApiFailure(
      {
        error: {
          code: "eCommerce:Order:0007",
          message: "Đơn đã được duyệt.",
          validationErrors: [{ message: "Không hợp lệ.", members: ["status"] }],
        },
      },
      403
    );
    expect(failure.status).toBe(403);
    expect(failure.code).toBe("eCommerce:Order:0007");
    expect(failure.fieldErrors).toEqual({ status: "Không hợp lệ." });
  });

  it("falls back to formErrors when no field matched", () => {
    const failure = normalizeApiFailure(
      { message: "Máy chủ đang bận." },
      503
    );
    expect(failure.fieldErrors).toEqual({});
    expect(failure.formErrors).toEqual(["Máy chủ đang bận."]);
    expect(failure.code).toBeNull();
  });

  it("treats an empty body as an empty failure", () => {
    expect(normalizeApiFailure(null, 500)).toEqual({
      status: 500,
      code: null,
      message: "",
      fieldErrors: {},
      formErrors: [],
    });
  });
});

interface TestValues {
  code: string;
  lines: { quantity: string }[];
}

function useTestForm() {
  return useForm<TestValues>({
    defaultValues: { code: "", lines: [{ quantity: "" }] },
  });
}

describe("applyFieldErrors", () => {
  it("sets matching field errors and puts unknown keys in the root error", () => {
    const { result } = renderHook(() => useTestForm());
    const failure = normalizeApiFailure(
      {
        details: [
          { field: "Code", message: "Mã là bắt buộc." },
          { field: "lines[0].quantity", message: "Số lượng phải lớn hơn 0." },
          { field: "LegacyField", message: "Trường cũ không còn." },
        ],
        message: "Dữ liệu không hợp lệ.",
      },
      400
    );

    act(() => {
      applyFieldErrors(result.current, failure);
    });

    expect(result.current.getFieldState("code").error?.message).toBe(
      "Mã là bắt buộc."
    );
    expect(result.current.getFieldState("lines.0.quantity").error?.message).toBe(
      "Số lượng phải lớn hơn 0."
    );
    const root =
      result.current.getFieldState("root" as FieldPath<TestValues>).error
        ?.message ?? "";
    expect(root).toContain("Trường cũ không còn.");
  });

  it("resolves aliases from fieldMap", () => {
    const { result } = renderHook(() => useTestForm());
    const failure = normalizeApiFailure(
      { errors: { UnitPrice: ["Giá không hợp lệ."] } },
      400
    );

    act(() => {
      applyFieldErrors(result.current, failure, {
        fieldMap: { UnitPrice: "code" },
      });
    });

    expect(result.current.getFieldState("code").error?.message).toBe(
      "Giá không hợp lệ."
    );
  });

  it("puts formErrors on the root error", () => {
    const { result } = renderHook(() => useTestForm());
    const failure = normalizeApiFailure(
      { message: "Không lưu được." },
      500
    );

    act(() => {
      applyFieldErrors(result.current, failure);
    });

    expect(
      result.current.getFieldState("root" as FieldPath<TestValues>).error
        ?.message
    ).toBe("Không lưu được.");
  });
});
