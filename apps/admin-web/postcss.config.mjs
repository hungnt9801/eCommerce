// Dùng object map thay vì mảng chuỗi: Next.js hiểu cả hai dạng, nhưng
// `postcss-load-config` mà Vite/Vitest dùng không load chuỗi trong mảng
// (nó coi mỗi phần tử chuỗi là plugin không hợp lệ). Object map được cả hai
// loader hỗ trợ nên test Vitest import CSS từ `@ecommerce/ui` không còn đỏ.
const config = {
  plugins: {
    "@tailwindcss/postcss": {},
  },
};

export default config;
