"use strict";

function gridShape(item, rotated = item.position?.rotated) {
    const {width, height} = item.grid;
    return rotated ? {width: height, height: width} : {width, height};
}

function orientGridIcon(node, rotated) {
    node.classList.toggle("rotated", Boolean(rotated));
}

function placeGridItem(node, item, position = item.position) {
    const {x, y, rotated} = position;
    const {width, height} = gridShape(item, rotated);
    node.style.gridColumn = `${x + 1} / span ${width}`;
    node.style.gridRow = `${y + 1} / span ${height}`;
    orientGridIcon(node, rotated);
}

function gridRect(item, position = item.position) {
    return {...position, ...gridShape(item, position.rotated)};
}

function rectanglesOverlap(a, b) {
    return a.x < b.x + b.width && b.x < a.x + a.width &&
           a.y < b.y + b.height && b.y < a.y + a.height;
}

function gridFits(rect, cells, ignored) {
    const {x, y, width, height} = rect;
    const columns = inventory.columns;
    return x >= 0 && y >= 0 && x + width <= columns &&
        (y + height - 1) * columns + x + width <= cells &&
        inventory.backpack.every(other => ignored.includes(other.instanceId) ||
            !rectanglesOverlap(rect, gridRect(other)));
}

// All pointer coordinates are already in the off-screen browser's CSS pixels.
function gridMetrics() {
    const cell = elements.grid.querySelector(".grid-cell").getBoundingClientRect();
    const gap = parseFloat(getComputedStyle(elements.grid).columnGap);
    return {left: cell.left, top: cell.top, gap, step: cell.width + gap};
}

function makeMovable(panel, handle) {
    let drag;
    handle.addEventListener("pointerdown", event => {
        if (event.button !== 0 || event.target.closest("button")) return;
        const rect = panel.getBoundingClientRect();
        drag = {x: event.clientX - rect.left, y: event.clientY - rect.top};
        handle.setPointerCapture(event.pointerId);
        event.preventDefault();
    });
    handle.addEventListener("pointermove", event => {
        if (!drag || !handle.hasPointerCapture(event.pointerId)) return;
        panel.style.left = Math.min(innerWidth - panel.offsetWidth,
            Math.max(0, event.clientX - drag.x)) + "px";
        panel.style.top = Math.min(innerHeight - panel.offsetHeight,
            Math.max(0, event.clientY - drag.y)) + "px";
    });
    handle.addEventListener("lostpointercapture", () => drag = null);
    window.addEventListener("blur", () => drag = null);
}

makeMovable(document.getElementById("inventory-window"),
    document.querySelector("#inventory-window .window-header"));
makeMovable(document.getElementById("loot-panel"), document.getElementById("loot-title"));
