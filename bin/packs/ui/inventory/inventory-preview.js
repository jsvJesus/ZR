"use strict";

(function () {
    const preview = document.getElementById(
        "character-preview"
    );

    if (!preview) {
        return;
    }

    const rotationSpeed = 0.012;

    let yaw = 0;

    let available = false;

    let activePointer = null;
    let previousX = 0;

    let frameRequested = false;

    function normalizeAngle(value) {
        const fullCircle =
            Math.PI * 2;

        return (
            (value + Math.PI) %
            fullCircle +
            fullCircle
        ) % fullCircle - Math.PI;
    }

    function publishView() {
        frameRequested = false;

        if (!available ||
            !window.CefSharp?.PostMessage) {
            return;
        }

        const state = {yaw};

        window.CefSharp.PostMessage(
            "preview:" +
            JSON.stringify(state)
        );
    }

    function scheduleViewUpdate() {
        if (frameRequested) {
            return;
        }

        frameRequested = true;

        requestAnimationFrame(
            publishView
        );
    }

    function stopRotation() {
        const pointerId =
            activePointer;

        activePointer = null;

        preview.classList.remove(
            "preview-rotating"
        );

        if (pointerId === null) {
            return;
        }

        try {
            if (preview.hasPointerCapture(
                pointerId)) {
                preview.releasePointerCapture(
                    pointerId
                );
            }
        } catch {
            // Захват уже освобождён браузером.
        }
    }

    window.setInventoryPreviewAvailable =
        function (value) {
            available = Boolean(value);

            document.body.classList.toggle(
                "inventory-preview-ready",
                available
            );

            if (!available) {
                stopRotation();

                return;
            }

            scheduleViewUpdate();
        };

    preview.addEventListener(
        "pointerdown",
        event => {
            if (!available ||
                event.button !== 0 ||
                activePointer !== null ||
                document.body.classList.contains(
                    "inventory-dragging")) {
                return;
            }

            activePointer =
                event.pointerId;

            previousX =
                event.clientX;

            preview.classList.add(
                "preview-rotating"
            );

            try {
                preview.setPointerCapture(
                    activePointer
                );
            } catch {
                // Используется существующий Win32-захват.
            }

            event.preventDefault();
        }
    );

    preview.addEventListener(
        "pointermove",
        event => {
            if (activePointer === null ||
                activePointer !== event.pointerId) {
                return;
            }

            const delta =
                event.clientX - previousX;

            previousX =
                event.clientX;

            yaw = normalizeAngle(
                yaw -
                delta * rotationSpeed
            );

            scheduleViewUpdate();

            event.preventDefault();
        }
    );

    preview.addEventListener(
        "pointerup",
        event => {
            if (activePointer !==
                event.pointerId) {
                return;
            }

            stopRotation();

            event.preventDefault();
        }
    );

    preview.addEventListener(
        "pointercancel",
        stopRotation
    );

    preview.addEventListener(
        "lostpointercapture",
        event => {
            if (activePointer ===
                event.pointerId) {
                stopRotation();
            }
        }
    );

    window.addEventListener(
        "blur",
        stopRotation
    );

    const cancelInventoryInteraction =
        window.cancelInventoryInteraction;

    window.cancelInventoryInteraction =
        function () {
            cancelWidgetDrag();
            stopRotation();

            cancelInventoryInteraction?.();
        };
})();
