"use strict";

const widgetPanels = [elements.bagWindow, elements.gearWindow, document.getElementById("loot-panel")];
const widgetPositions = new Map();
const widgetBounds = new Map();
let widgetDrag = null;
let layoutPending = false;

function postWidgetEvent(panel, action, rect = {}) {
    window.CefSharp?.PostMessage("widget:" + JSON.stringify({id: panel.id, action, ...rect}));
}

window.updateWidgetLayout = widgets => {
    for (const widget of widgets) {
        const panel = document.getElementById(widget.id);
        if (!panel) continue;
        panel.style.zIndex = widget.zIndex;
        if (widget.isMovable && widget.x != null && !widgetPositions.has(panel)) {
            widgetPositions.set(panel, {x: widget.x, y: widget.y});
        }
    }
    scheduleWidgetLayout();
};

function cancelWidgetDrag() {
    if (!widgetDrag) return;
    const {handle, pointerId} = widgetDrag;
    widgetDrag = null;
    if (handle.hasPointerCapture(pointerId)) handle.releasePointerCapture(pointerId);
}

for (const panel of widgetPanels) {
    const handle = panel.querySelector(".window-header");
    handle.addEventListener("pointerdown", event => {
        postWidgetEvent(panel, "front");
        if (event.button !== 0 || event.target.closest("button")) return;
        const rect = panel.getBoundingClientRect();
        widgetDrag = {
            panel, handle, pointerId: event.pointerId,
            dx: event.clientX - rect.left, dy: event.clientY - rect.top
        };
        handle.setPointerCapture(event.pointerId);
        event.preventDefault();
    });
    handle.addEventListener("pointermove", event => {
        if (widgetDrag?.pointerId !== event.pointerId || widgetDrag.handle !== handle) return;
        widgetPositions.set(panel, {
            x: event.clientX - widgetDrag.dx, y: event.clientY - widgetDrag.dy
        });
        scheduleWidgetLayout();
    });
    handle.addEventListener("lostpointercapture", cancelWidgetDrag);
}

window.addEventListener("blur", cancelWidgetDrag);
window.addEventListener("resize", scheduleWidgetLayout);

function scheduleWidgetLayout() {
    if (layoutPending) return;
    layoutPending = true;
    requestAnimationFrame(updateWidgetGeometry);
}

function rectOf(element) {
    const rect = element.getBoundingClientRect();
    const x = Math.round(rect.left);
    const y = Math.round(rect.top);
    return {x, y, width: Math.round(rect.right) - x, height: Math.round(rect.bottom) - y};
}

function placeWidget(panel) {
    if (panel === elements.gearWindow) {
        const availableHeight = Math.max(1, innerHeight - elements.quickSlots.offsetHeight - 6);
        const scale = Math.min(1, innerWidth / panel.offsetWidth, availableHeight / panel.offsetHeight);
        panel.style.setProperty("--widget-scale", scale);
    }

    const rect = panel.getBoundingClientRect();
    const position = widgetPositions.get(panel) || {
        x: panel === elements.gearWindow ? innerWidth - rect.width - 14 : rect.x,
        y: rect.y
    };
    const x = Math.max(0, Math.min(position.x, innerWidth - rect.width));
    const bottom = panel === elements.gearWindow && !widgetPositions.has(panel)
        ? innerHeight - elements.quickSlots.offsetHeight - 6 : innerHeight;
    const y = Math.max(0, Math.min(position.y, bottom - rect.height));
    panel.style.left = x + "px";
    panel.style.top = y + "px";
    if (!widgetPositions.has(panel) || widgetDrag?.panel === panel)
        widgetPositions.set(panel, {x, y});
}

function updateWidgetGeometry() {
    layoutPending = false;
    const quick = elements.quickSlots;
    quick.style.setProperty("--widget-scale", Math.min(1,
        Math.max(1, innerWidth - 8) / quick.offsetWidth, Math.max(1, innerHeight - 6) / quick.offsetHeight));

    const visiblePanels = widgetPanels.filter(panel => !panel.hidden);
    for (const panel of visiblePanels) placeWidget(panel);
    for (const panel of [...visiblePanels, quick]) {
        const rect = rectOf(panel);
        const previous = widgetBounds.get(panel);
        if (previous && Object.keys(rect).every(key => previous[key] === rect[key])) continue;
        widgetBounds.set(panel, rect);
        postWidgetEvent(panel, "layout", rect);
    }

    const gear = elements.gearWindow;
    const preview = document.getElementById("character-preview");
    const bounds = gear.hidden || preview.closest("[hidden]") ? null : rectOf(preview);
    let visible = bounds ? [bounds] : [];
    for (const panel of [...visiblePanels, quick]) {
        if (Number(panel.style.zIndex) <= Number(gear.style.zIndex)) continue;
        const cover = rectOf(panel);
        visible = visible.flatMap(rect => subtractCover(rect, cover));
    }

    window.CefSharp?.PostMessage("geometry:" + JSON.stringify({
        screenWidth: innerWidth, screenHeight: innerHeight, bounds, visible
    }));
}

// Keep the projection fixed while clipping the fragments covered by higher windows.
function subtractCover(rect, cover) {
    if (!rectanglesOverlap(rect, cover)) return [rect];
    const left = Math.max(rect.x, cover.x);
    const top = Math.max(rect.y, cover.y);
    const right = Math.min(rect.x + rect.width, cover.x + cover.width);
    const bottom = Math.min(rect.y + rect.height, cover.y + cover.height);
    return [
        {x: rect.x, y: rect.y, width: rect.width, height: top - rect.y},
        {x: rect.x, y: bottom, width: rect.width, height: rect.y + rect.height - bottom},
        {x: rect.x, y: top, width: left - rect.x, height: bottom - top},
        {x: right, y: top, width: rect.x + rect.width - right, height: bottom - top}
    ].filter(part => part.width > 0 && part.height > 0);
}

const widgetObserver = new ResizeObserver(scheduleWidgetLayout);
for (const panel of [...widgetPanels, elements.quickSlots]) widgetObserver.observe(panel);
