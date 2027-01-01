namespace Cropper.Blazor.IntegrationTests.Pages;

internal static class PerformanceBrowserScripts
{
    public const string DragSelection60FramesScript = """
        const selection = document.querySelector('cropper-selection');
        if (!selection) return { error: 'Missing cropper-selection' };
        const samples = [];
        let maxObservedWidth = 0;
        let minObservedWidth = Number.POSITIVE_INFINITY;
        const startX = Number(selection.x) || 20;
        const startY = Number(selection.y) || 20;
        const totalStart = performance.now();
        for (let i = 0; i < 60; i++) {
            const targetW = 80 + ((i * 19) % 260);
            const targetH = 60 + ((i * 13) % 200);
            const t0 = performance.now();
            selection.$change(startX, startY, targetW, targetH);
            const dt = performance.now() - t0;
            samples.push(dt);
            const actualW = Number(selection.width);
            if (actualW > maxObservedWidth) maxObservedWidth = actualW;
            if (actualW < minObservedWidth) minObservedWidth = actualW;
        }
        const totalMs = performance.now() - totalStart;
        samples.sort((a, b) => a - b);
        const medianMs = samples[Math.floor(samples.length / 2)];
        const p95Ms = samples[Math.min(samples.length - 1, Math.floor(samples.length * 0.95))];
        return {
            totalMs,
            medianMs,
            p95Ms,
            maxObservedWidth,
            minObservedWidth
        };
        """;

    public const string ViewportResizeBurstScript = """
        const done = arguments[arguments.length - 1];
        const container = document.querySelector('.studio-canvas-host')
            || document.querySelector('cropper-canvas')?.parentElement;
        const canvas = document.querySelector('cropper-canvas');
        if (!container || !canvas) {
            done({ error: 'Missing cropper container or canvas' });
            return;
        }
        const originalStyleWidth = container.style.width;
        const originalRect = canvas.getBoundingClientRect();
        let longTasks = 0;
        let observer = null;
        if (typeof PerformanceObserver !== 'undefined') {
            try {
                observer = new PerformanceObserver((list) => {
                    for (const entry of list.getEntries()) {
                        if (entry.duration > 50) longTasks++;
                    }
                });
                observer.observe({ type: 'longtask', buffered: false });
            } catch {
                observer = null;
            }
        }
        const baseWidth = Math.max(320, Math.round(originalRect.width));
        const start = performance.now();
        let step = 0;
        const totalSteps = 25;
        const tick = () => {
            if (step < totalSteps) {
                const delta = (step % 2 === 0 ? -1 : 1) * (40 + (step % 5) * 15);
                container.style.width = `${Math.max(240, baseWidth + delta)}px`;
                step++;
                requestAnimationFrame(tick);
                return;
            }
            container.style.width = originalStyleWidth;
            requestAnimationFrame(() => {
                requestAnimationFrame(() => {
                    const totalMs = performance.now() - start;
                    if (observer) observer.disconnect();
                    const sel = document.querySelector('cropper-selection');
                    const canvasRect = canvas.getBoundingClientRect();
                    done({
                        totalMs,
                        longTasks,
                        canvasWidth: canvasRect.width,
                        selectionWidth: sel ? Number(sel.width) : 0,
                        selectionHeight: sel ? Number(sel.height) : 0
                    });
                });
            });
        };
        requestAnimationFrame(tick);
        """;

    public const string MultiSelection20BenchmarkScript = """
        const s = window.cropper?.state;
        if (!s || s.instances.size === 0) return { error: 'No active cropper instance' };
        const [id] = s.instances.keys();
        const canvas = s.instances.get(id)?.getCropperCanvas?.();
        if (!canvas) return { error: 'Missing cropper canvas' };

        const instanceOpts = s.instanceOptions.get(id);
        const originalMaxCount = instanceOpts ? instanceOpts.selectionMaximumCount : undefined;
        if (instanceOpts) {
            instanceOpts.selectionMaximumCount = 25;
        }

        try {
            const existingCount = canvas.querySelectorAll('cropper-selection').length;
            for (let i = existingCount; i < 20; i++) {
                window.cropper.createSelection(id, 10 + (i % 5) * 35, 10 + Math.floor(i / 5) * 35, 60, 45);
            }

            window.cropper.setSelectionLimits(id, { minWidth: 40, maxWidth: 160, minHeight: 30, maxHeight: 140 });
            for (let i = 0; i < 20; i += 2) {
                window.cropper.setSelectionLimitsByIndex(id, i, { minWidth: 50, maxWidth: 120 });
            }

            const selections = Array.from(canvas.querySelectorAll('cropper-selection'));
            const t0 = performance.now();
            for (let round = 0; round < 3; round++) {
                for (let i = 0; i < selections.length; i++) {
                    const sel = selections[i];
                    sel.$change(12 + (i % 4) * 20, 12 + Math.floor(i / 4) * 20, 220, 180);
                }
            }
            const totalMs = performance.now() - t0;
            const maxEvenWidth = Math.max(...selections.filter((_, idx) => idx % 2 === 0).map(sel => Number(sel.width)));
            const maxOddWidth = Math.max(...selections.filter((_, idx) => idx % 2 === 1).map(sel => Number(sel.width)));
            const count = selections.length;

            // Clean up extra selections back to 1 and clear global + index-0 limits
            for (let i = count - 1; i >= 1; i--) {
                window.cropper.removeSelectionByIndex(id, i);
            }
            window.cropper.setSelectionLimitsByIndex(id, 0, null);
            window.cropper.setSelectionLimits(id, null);

            return {
                count,
                totalMs,
                maxEvenWidth,
                maxOddWidth,
                remainingIndexLimits: s.selectionIndexLimits?.get(id)?.size ?? 0
            };
        } finally {
            if (instanceOpts) {
                instanceOpts.selectionMaximumCount = originalMaxCount;
            }
        }
        """;

    public const string InitDestroyCyclesScript = """
        const done = arguments[arguments.length - 1];
        const host = document.createElement('div');
        host.style.cssText = 'position:fixed;left:-9999px;top:0;width:300px;height:200px;';
        document.body.appendChild(host);

        const sampleSrc =
            "data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='200' height='150'%3E" +
            "%3Crect width='200' height='150' fill='%233399ff'/%3E%3C/svg%3E";
        const dummyDotNet = { invokeMethodAsync: () => Promise.resolve() };
        const beforeInstances = window.cropper?.state?.instances?.size ?? 0;
        const heapBefore = performance.memory ? performance.memory.usedJSHeapSize : null;
        const start = performance.now();
        const cycles = 40;

        for (let i = 0; i < cycles; i++) {
            const id = `perf-cycle-${i}-${Date.now()}`;
            const img = document.createElement('img');
            img.src = sampleSrc;
            host.appendChild(img);
            window.cropper.initCropper(id, img, { autoCrop: true, responsive: true }, dummyDotNet);
            window.cropper.setSelectionLimits(id, { minWidth: 30, maxWidth: 180 });
            window.cropper.setSelectionLimitsByIndex(id, 0, { minHeight: 20 });
            window.cropper.destroy(id);
            host.innerHTML = '';
        }

        const totalMs = performance.now() - start;
        host.remove();
        const afterInstances = window.cropper?.state?.instances?.size ?? 0;
        const heapAfter = performance.memory ? performance.memory.usedJSHeapSize : null;
        done({
            cycles,
            totalMs,
            beforeInstances,
            afterInstances,
            heapDeltaMb: heapBefore !== null && heapAfter !== null
                ? (heapAfter - heapBefore) / (1024 * 1024)
                : null
        });
        """;
}

