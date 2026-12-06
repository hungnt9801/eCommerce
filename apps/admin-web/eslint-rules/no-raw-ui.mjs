// @ts-check
/**
 * Luật ESLint nội bộ của `apps/admin-web` cho `U51-2`
 * (`docs/ui/01-kien-truc-ui.md` §18.2, L1–L4).
 *
 * Không dùng `no-restricted-syntax`/esquery vì miễn trừ cần xét **tổ tiên gần**
 * (`<form method="get">` hoặc `<FilterBar asForm method="get">`) và thuộc tính
 * `type` — viết rule rõ ràng dễ đọc, dễ đếm, dễ đổi mức `warn` → `error`.
 *
 * Miễn trừ đã mã hoá:
 * - L1 `<button>`: không miễn trừ.
 * - L2 `<input>`: `type="hidden"` (plumbing form GET / server action); native
 *   `type="checkbox"` nằm trong form GET (giữ lọc no-JS).
 * - L3 `<select>`: nằm trong form GET (`<form method="get">` hoặc
 *   `<FilterBar asForm method="get">`; `FilterBar` render `<form>` thật khi
 *   `asForm` — xem `packages/ui/src/patterns/FilterBar/FilterBar.tsx:347`).
 * - L4: chuỗi màu literal `#hex` / `rgb()` / `hsl()`; `var(--…)` không phải
 *   literal nên không bị bắt.
 */

/** Thẻ HTML thô bị cấm dùng trực tiếp trong app/components. */
const RAW_ELEMENTS = new Set(["button", "input", "select"]);

/**
 * Lấy giá trị chuỗi tĩnh của một thuộc tính JSX (`x="…"` hoặc `x={"…"}`).
 * @param {import("estree").JSXAttribute["value"] | undefined} value
 * @returns {string | null}
 */
function staticString(value) {
  if (!value) return null;
  if (value.type === "Literal" && typeof value.value === "string") return value.value;
  if (
    value.type === "JSXExpressionContainer" &&
    value.expression.type === "Literal" &&
    typeof value.expression.value === "string"
  ) {
    return value.expression.value;
  }
  return null;
}

/**
 * @param {import("estree").JSXOpeningElement} node
 * @param {string} name
 * @returns {import("estree").JSXAttribute | null}
 */
function findAttr(node, name) {
  for (const attr of node.attributes) {
    if (attr.type === "JSXAttribute" && attr.name.type === "JSXIdentifier" && attr.name.name === name) {
      return attr;
    }
  }
  return null;
}

/**
 * @param {import("estree").JSXOpeningElement} node
 * @param {string} name
 */
function hasAttr(node, name) {
  return Boolean(findAttr(node, name));
}

/**
 * Tên phần tử nếu là thẻ thường (`<div>`), bỏ qua member/namespace (`<A.B>`).
 * @param {import("estree").Node} node
 * @returns {string | null}
 */
function plainName(node) {
  if (node.type !== "JSXElement") return null;
  const name = node.openingElement.name;
  return name.type === "JSXIdentifier" ? name.name : null;
}

/**
 * Tổ tiên gần nhất render `<form>` thật và có `method="get"` hay không.
 * Nhận cả `<form>` thô lẫn `<FilterBar asForm>` (render `<form>` thật).
 * @param {import("estree").Node} node
 * @returns {boolean}
 */
function nearestFormIsGet(node) {
  /** @type {import("estree").Node | undefined} */
  let parent = node.parent;
  while (parent) {
    const name = plainName(parent);
    if (name === "form") {
      return (staticString(findAttr(parent.openingElement, "method")?.value) ?? "").toLowerCase() === "get";
    }
    if (name === "FilterBar" && hasAttr(parent.openingElement, "asForm")) {
      return (staticString(findAttr(parent.openingElement, "method")?.value) ?? "").toLowerCase() === "get";
    }
    parent = parent.parent;
  }
  return false;
}

/** Hex màu hợp lệ (3/4/6/8 chữ số, không dính thêm ký tự hex). */
const HEX_COLOR = /#(?:[0-9a-fA-F]{8}|[0-9a-fA-F]{6}|[0-9a-fA-F]{3,4})(?![0-9a-fA-F])/;
/** Hàm màu CSS: `rgb(`, `rgba(`, `hsl(`, `hsla(`. */
const COLOR_FN = /\b(?:rgba?|hsla?)\s*\(/;

/**
 * @param {string} text
 * @returns {boolean}
 */
function containsColorLiteral(text) {
  return HEX_COLOR.test(text) || COLOR_FN.test(text);
}

/** @type {import("eslint").Rule.RuleModule} */
const noRawUiElements = {
  meta: {
    type: "problem",
    docs: {
      description:
        "Cấm <button>/<input>/<select> thô trong app/** và components/** (U51-2 L1–L3); miễn trừ §18.2.",
    },
    schema: [],
    messages: {
      rawButton: "Dùng `Button`/`IconButton` của @ecommerce/ui thay `<button>` thô (L1).",
      rawInput:
        "Dùng `Input`/`Checkbox` của @ecommerce/ui thay `<input>` thô (L2). Chỉ miễn trừ `type=\"hidden\"` và `type=\"checkbox\"` trong form GET.",
      rawSelect:
        "Dùng `Select` của @ecommerce/ui thay `<select>` thô (L3). Chỉ miễn trừ `<select>` trong form GET (`<form method=\"get\">`/`<FilterBar asForm>`).",
    },
  },
  create(context) {
    return {
      JSXOpeningElement(node) {
        const name = node.name.type === "JSXIdentifier" ? node.name.name : null;
        if (!name || !RAW_ELEMENTS.has(name)) return;

        if (name === "button") {
          context.report({ node, messageId: "rawButton" });
          return;
        }

        const typeAttr = findAttr(node, "type");
        const typeValue = (staticString(typeAttr?.value) ?? "").toLowerCase();

        if (name === "input") {
          if (typeValue === "hidden") return;
          if (typeValue === "checkbox" && nearestFormIsGet(node)) return;
          context.report({ node, messageId: "rawInput" });
          return;
        }

        // name === "select"
        if (nearestFormIsGet(node)) return;
        context.report({ node, messageId: "rawSelect" });
      },
    };
  },
};

/** @type {import("eslint").Rule.RuleModule} */
const noColorLiterals = {
  meta: {
    type: "problem",
    docs: {
      description: "Cấm màu literal #hex/rgb()/hsl() trong chuỗi; dùng token var(--…) (U51-2 L4).",
    },
    schema: [],
    messages: {
      colorLiteral:
        "Màu literal trong chuỗi; dùng token `var(--…)` (D2, L4). Giá trị: {{value}}",
    },
  },
  create(context) {
    /**
     * @param {import("estree").Node} node
     * @param {string} raw
     */
    function check(node, raw) {
      if (raw && containsColorLiteral(raw)) {
        context.report({ node, messageId: "colorLiteral", data: { value: raw } });
      }
    }

    return {
      Literal(node) {
        if (typeof node.value === "string") check(node, node.value);
      },
      TemplateLiteral(node) {
        for (const quasi of node.quasis) {
          check(quasi, quasi.value.cooked ?? quasi.value.raw);
        }
      },
    };
  },
};

export default {
  rules: {
    "no-raw-ui-elements": noRawUiElements,
    "no-color-literals": noColorLiterals,
  },
};
