import { useEffect } from "react";
import type { Decorator, Preview } from "@storybook/nextjs-vite";
import { withThemeByDataAttribute } from "@storybook/addon-themes";
import "../src/tokens/tokens.css";
import "../src/tokens/theme.css";

/**
 * Đặt `data-density` + `lang` lên `<html>` của iframe theo toolbar global.
 * (Theme sáng/tối do `withThemeByDataAttribute` quản `data-theme`.)
 */
const withDensityAndLocale: Decorator = (Story, context) => {
  const density = String(context.globals.density ?? "comfortable");
  const locale = String(context.globals.locale ?? "vi");

  useEffect(() => {
    const root = document.documentElement;
    root.setAttribute("data-density", density);
    root.setAttribute("lang", locale);
  }, [density, locale]);

  return <Story />;
};

const preview: Preview = {
  parameters: {
    layout: "fullscreen",
    a11y: { test: "todo" },
  },
  globalTypes: {
    density: {
      description: "Mật độ hiển thị",
      toolbar: {
        title: "Mật độ",
        icon: "component",
        items: [
          { value: "comfortable", title: "Comfortable" },
          { value: "compact", title: "Compact" },
        ],
        dynamicTitle: true,
      },
    },
    locale: {
      description: "Ngôn ngữ (affordance — WP-42 chưa có i18n)",
      toolbar: {
        title: "Ngôn ngữ",
        icon: "globe",
        items: [
          { value: "vi", title: "Tiếng Việt" },
          { value: "en", title: "English" },
        ],
        dynamicTitle: true,
      },
    },
  },
  initialGlobals: {
    theme: "Sáng",
    density: "comfortable",
    locale: "vi",
  },
  decorators: [
    withThemeByDataAttribute({
      themes: { "Sáng": "light", "Tối": "dark" },
      defaultTheme: "Sáng",
      attributeName: "data-theme",
    }),
    withDensityAndLocale,
  ],
};

export default preview;
