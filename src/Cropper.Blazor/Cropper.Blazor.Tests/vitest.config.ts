import { defineConfig } from "vitest/config";

export default defineConfig({
  resolve: {
    alias: {
      cropperjs: new URL("../Cropper.Blazor/node_modules/cropperjs/dist/cropper.js", import.meta.url).pathname.replace(
        /^\/([A-Za-z]:\/)/,
        "$1",
      ),
    },
  },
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
      allowExternal: true,
      reportsDirectory: "../Cropper.Blazor/coverage",
      reporter: ["text", "html", "cobertura", "json"],
      thresholds: {
        statements: 100,
        branches: 100,
        functions: 100,
        lines: 100,
      },
      include: [
        "**/Cropper.Blazor/Cropper/commands/cropperCanvasInteropCommands.ts",
        "**/Cropper.Blazor/Cropper/commands/cropperDataInteropCommands.ts",
        "**/Cropper.Blazor/Cropper/commands/cropperElementEventCommands.ts",
        "**/Cropper.Blazor/Cropper/commands/cropperElementInteropCommands.ts",
        "**/Cropper.Blazor/Cropper/commands/cropperImageInteropCommands.ts",
        "**/Cropper.Blazor/Cropper/commands/cropperSelectionInteropCommands.ts",
        "**/Cropper.Blazor/Cropper/commands/cropperViewerInteropCommands.ts",
        "**/Cropper.Blazor/Cropper/constants/cropperInteropConstants.ts",
        "**/Cropper.Blazor/Cropper/helpers/blob-helper.ts",
        "**/Cropper.Blazor/Cropper/helpers/cropper-url-image-helper.ts",
        "**/Cropper.Blazor/Cropper/helpers/cropperEventHelpers.ts",
        "**/Cropper.Blazor/Cropper/helpers/cropperResizeObserver.ts",
        "**/Cropper.Blazor/Cropper/helpers/cropperTemplateBuilder.ts",
        "**/Cropper.Blazor/Cropper/helpers/dotNetInteropHelpers.ts",
        "**/Cropper.Blazor/Cropper/services/cropperBackgroundExports.ts",
        "**/Cropper.Blazor/Cropper/services/cropperDomEventBridge.ts",
        "**/Cropper.Blazor/Cropper/services/cropperEventDispatcher.ts",
        "**/Cropper.Blazor/Cropper/services/cropperInstanceManager.ts",
        "**/Cropper.Blazor/Cropper/services/cropperOptionsApplier.ts",
      ],
      exclude: [
        "**/*.d.ts",
        "**/*.spec.*",
        "**/*.test.*",
        "**/Cropper.Blazor/Cropper/**/*.types.ts",
        "**/Cropper.Blazor/Cropper/types/**",
        "test-utils/**",
        "node_modules/**",
        "dist/**",
      ],
    },
  },
});
