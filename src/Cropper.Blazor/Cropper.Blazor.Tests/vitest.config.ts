import { defineConfig } from "vitest/config";

export default defineConfig({
  test: {
    globals: true,
    environment: "jsdom",
    include: ["Cropper/**/*.{test,spec}.{ts,tsx,js,jsx}"],
    fileParallelism: true,
    isolate: true,
    pool: "forks",
    coverage: {
      provider: "istanbul",
      enabled: false,
      reportsDirectory: "../Cropper.Blazor.Tests/coverage",
      reporter: ["text", "html", "cobertura"],
      allowExternal: true,
      exclude: ["**/*.d.ts", "**/*.spec.*", "**/*.test.*", "node_modules/**", "dist/**"],
    },
  },
});
