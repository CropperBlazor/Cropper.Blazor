import { describe, expect, it } from "vitest";
import { ACTION_MOVE, ACTION_NONE, ACTION_SELECT } from "cropperjs";
import {
  booleanAttribute,
  buildCropperTemplate,
  escapeAttribute,
  getCanvasAction,
  getInitialCoverage,
  getResizeHandles,
  getSelectionMoveAction,
  numberAttribute,
  resizeHandleAttributes,
  stringAttribute,
} from "./cropperTemplateBuilder";

describe("cropperTemplateBuilder coverage", () => {
  describe("action and attribute helpers", () => {
    it("resolves canvas drag actions and selection move actions", () => {
      expect(getCanvasAction("crop")).toBe(ACTION_SELECT);
      expect(getCanvasAction(ACTION_SELECT)).toBe(ACTION_SELECT);
      expect(getCanvasAction(ACTION_MOVE)).toBe(ACTION_MOVE);
      expect(getCanvasAction("other")).toBe(ACTION_NONE);

      expect(getSelectionMoveAction(ACTION_NONE)).toBe(ACTION_NONE);
      expect(getSelectionMoveAction(ACTION_MOVE)).toBe(ACTION_MOVE);
      expect(getSelectionMoveAction("other")).toBe(ACTION_SELECT);
    });

    it("computes initial coverage from autoCrop and autoCropArea", () => {
      expect(getInitialCoverage({ autoCrop: false } as any)).toBe(0);
      expect(getInitialCoverage({ autoCropArea: 0.8 } as any)).toBe(0.8);
      expect(getInitialCoverage({} as any)).toBe(0.5);
    });

    it("formats and escapes boolean, numeric, and string HTML attributes", () => {
      expect(booleanAttribute("hidden", true)).toBe("hidden");
      expect(booleanAttribute("hidden", false)).toBe("");
      expect(numberAttribute("x", 12)).toBe('x="12"');
      expect(numberAttribute("x", null)).toBe("");
      expect(escapeAttribute('a&b"c<d>')).toBe("a&amp;b&quot;c&lt;d&gt;");
      expect(stringAttribute("alt", "")).toBe("");
      expect(stringAttribute("alt", "hi")).toBe('alt="hi"');
    });

    it("builds resize handles and attributes based on options", () => {
      expect(getResizeHandles({ cropBoxResizable: false } as any)).toBe("");
      expect(resizeHandleAttributes({ resizeHandleHidden: true } as any)).toContain("hidden");
    });
  });

  describe("buildCropperTemplate", () => {
    it("builds default template when options are null or empty", () => {
      expect(buildCropperTemplate(null)).toContain("<cropper-canvas");

      const defaultTpl = buildCropperTemplate({} as any);
      expect(defaultTpl).toContain("<cropper-canvas");
      expect(defaultTpl).toContain("<cropper-shade");
      expect(defaultTpl).toContain("<cropper-grid");
      expect(defaultTpl).toContain("<cropper-crosshair");
    });

    it("omits optional visual elements and serializes full v2 nested options", () => {
      const minimalTpl = buildCropperTemplate({
        correlationId: "cid-1",
        modal: false,
        guides: false,
        center: false,
        highlight: false,
        autoCrop: false,
        canvasOptions: {
          hidden: true,
          background: false,
          disabled: true,
          scaleStep: 0.2,
          themeColor: "#111",
          slottable: true,
        },
        imageOptions: {
          hidden: true,
          rotatable: false,
          scalable: false,
          skewable: false,
          translatable: false,
          initialFit: "contain",
          maxFit: "cover",
          minFit: "contain",
          maxInset: "0",
          minInset: "0",
          zoomAroundCenter: true,
          alt: "img",
          slottable: true,
        },
        shadeOptions: {
          hidden: false,
          x: 1,
          y: 2,
          width: 3,
          height: 4,
          borderRadius: "5px",
          themeColor: "#222",
          slottable: true,
        },
        handleOptions: {
          action: "move",
          hidden: true,
          plain: false,
          themeColor: "#333",
          slottable: true,
        },
        selectionOptions: {
          hidden: true,
          x: 1,
          y: 2,
          width: 3,
          height: 4,
          initialCoverage: 0.7,
          aspectRatio: 1,
          borderRadius: "4px",
          initialAspectRatio: 1,
          dynamic: true,
          linked: true,
          maxInset: "1px",
          minInset: "1px",
          movable: false,
          resizable: false,
          resizeAroundCenter: true,
          zoomable: true,
          zoomAroundCenter: true,
          multiple: true,
          keyboard: true,
          outlined: true,
          precise: true,
          slottable: true,
        },
        gridOptions: {
          hidden: true,
          rows: 4,
          columns: 4,
          bordered: false,
          covered: false,
          themeColor: "#444",
          slottable: true,
        },
        crosshairOptions: { hidden: true, centered: false, themeColor: "#555", slottable: true },
        moveHandleOptions: { action: "none", hidden: true, themeColor: "#666", slottable: true },
        resizeHandleOptions: { hidden: true, themeColor: "#777", slottable: true },
      } as any);

      expect(minimalTpl).not.toContain("<cropper-shade");
      expect(minimalTpl).not.toContain("<cropper-grid");
      expect(minimalTpl).not.toContain("<cropper-crosshair");
    });
  });
});
