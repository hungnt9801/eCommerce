import { act, render, renderHook, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { axe } from "jest-axe";
import { beforeEach, describe, expect, it, vi } from "vitest";

import type { UiApiFailure } from "../../lib/api-failure";
import { useApiErrorToast } from "./useApiErrorToast";

const toastMock = vi.hoisted(() => ({
  show: vi.fn(),
  dismiss: vi.fn(),
}));

vi.mock("../../primitives/Toast/Toast", () => ({
  useToast: () => toastMock,
}));

function failure(overrides: Partial<UiApiFailure> = {}): UiApiFailure {
  return {
    status: 500,
    code: null,
    message: "Không lưu được dữ liệu",
    fieldErrors: {},
    formErrors: [],
    ...overrides,
  };
}

describe("useApiErrorToast", () => {
  beforeEach(() => {
    toastMock.show.mockReset();
    toastMock.dismiss.mockReset();
    let nextId = 1;
    toastMock.show.mockImplementation(() => nextId++);
  });

  it("shows one error toast for a non-field failure", () => {
    const { result } = renderHook(() => useApiErrorToast());

    act(() => {
      result.current(
        failure({
          code: "eCommerce:Order:1001",
          message: "Không lưu được đơn hàng",
        })
      );
    });

    expect(toastMock.show).toHaveBeenCalledTimes(1);
    expect(toastMock.show.mock.calls[0][0]).toBe("error");

    const content = toastMock.show.mock.calls[0][1];
    render(<div data-theme="light">{content}</div>);
    expect(screen.getByText("Không lưu được đơn hàng")).toBeTruthy();
    const code = screen.getByText("eCommerce:Order:1001");
    expect(code.className).toContain("ui-api-error-toast__code");
  });

  it("does not toast when the failure only carries field errors", () => {
    const { result } = renderHook(() => useApiErrorToast());

    act(() => {
      result.current(
        failure({
          fieldErrors: { code: "Mã là bắt buộc", quantity: "Số lượng > 0" },
        })
      );
    });

    expect(toastMock.show).not.toHaveBeenCalled();
  });

  it("toasts only the form-level summary when field errors exist", () => {
    const { result } = renderHook(() => useApiErrorToast());

    act(() => {
      result.current(
        failure({
          fieldErrors: { code: "Mã là bắt buộc" },
          formErrors: ["Phiên bản đơn hàng đã thay đổi."],
        })
      );
    });

    expect(toastMock.show).toHaveBeenCalledTimes(1);
    const content = toastMock.show.mock.calls[0][1];

    render(<div data-theme="light">{content}</div>);
    expect(screen.getByText("Phiên bản đơn hàng đã thay đổi.")).toBeTruthy();
    expect(screen.queryByText("Mã là bắt buộc")).toBeNull();
  });

  it("replaces the previous toast when the same toastId repeats", () => {
    const { result } = renderHook(() => useApiErrorToast());

    act(() => {
      result.current(failure({ message: "Lần 1" }), { toastId: "save-order" });
    });
    act(() => {
      result.current(failure({ message: "Lần 2" }), { toastId: "save-order" });
    });

    expect(toastMock.show).toHaveBeenCalledTimes(2);
    expect(toastMock.dismiss).toHaveBeenCalledWith(1);
  });

  it("passes the app-owned close label through to the toast", () => {
    const { result } = renderHook(() => useApiErrorToast({ close: "Đóng" }));

    act(() => {
      result.current(failure());
    });

    expect(toastMock.show.mock.calls[0][2]).toMatchObject({
      labels: { close: "Đóng" },
    });
  });

  it("fires from a click handler through user-event", async () => {
    const user = userEvent.setup();

    function Harness() {
      const show = useApiErrorToast();
      return (
        <button type="button" onClick={() => show(failure())}>
          Lưu
        </button>
      );
    }

    render(<Harness />);
    await user.click(screen.getByRole("button", { name: "Lưu" }));

    expect(toastMock.show).toHaveBeenCalledTimes(1);
    expect(toastMock.show.mock.calls[0][0]).toBe("error");
  });

  it("has no axe violations in the light and dark themes", async () => {
    const { result } = renderHook(() =>
      useApiErrorToast({ errorTitle: "Có lỗi xảy ra" })
    );

    act(() => {
      result.current(failure({ code: "eCommerce:Order:1001" }));
    });
    const content = toastMock.show.mock.calls[0][1];

    const light = render(<div data-theme="light">{content}</div>);
    expect(await axe(light.container)).toHaveNoViolations();
    light.unmount();

    const dark = render(<div data-theme="dark">{content}</div>);
    expect(await axe(dark.container)).toHaveNoViolations();
  });
});
