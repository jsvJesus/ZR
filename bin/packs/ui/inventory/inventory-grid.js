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
        const prefix = panel.id === "inventory-window" &&
            document.body.classList.contains("inventory-only") ? "--bag-" : "--panel-";
        panel.style.setProperty(prefix + "x", Math.max(0, Math.min(innerWidth - panel.offsetWidth,
            event.clientX - drag.x)) + "px");
        panel.style.setProperty(prefix + "y", Math.max(0, Math.min(innerHeight - panel.offsetHeight,
            event.clientY - drag.y)) + "px");
    });
    handle.addEventListener("lostpointercapture", () => drag = null);
    window.addEventListener("blur", () => drag = null);
}

function renderStorageGrid(grid, items, columns, cells, baseSlots, createSlot) {
    const viewport = grid.parentElement;
    const {scrollTop, scrollLeft} = viewport;
    const layout = [columns, cells, baseSlots].join("/");
    if (grid.dataset.layout !== layout) {
        grid.dataset.layout = layout;
        grid.closest(".storage-window").style.setProperty("--columns", columns);
        const background = document.createDocumentFragment();
        for (let index = 0; index < cells; index++) {
            const cell = createElement("div", "slot grid-cell");
            if (grid.id === "inventory-grid") {
                cell.dataset.container = "backpack";
                cell.dataset.slotIndex = index;
                cell.classList.toggle("backpack-extension", index >= baseSlots);
            }
            cell.style.gridColumn = index % columns + 1;
            cell.style.gridRow = Math.floor(index / columns) + 1;
            background.appendChild(cell);
        }
        grid.querySelectorAll(".grid-cell").forEach(cell => cell.remove());
        grid.prepend(background);
    }

    // Move unchanged items in place, keeping decoded images and hover targets.
    const remaining = new Map(Array.from(grid.querySelectorAll(".grid-item"),
        slot => [slot.dataset.instanceId, slot]));
    for (const item of items) {
        let slot = remaining.get(item.instanceId);
        remaining.delete(item.instanceId);
        const old = slot?.inventoryItem;
        if (!old || old.icon !== item.icon || old.typeId !== item.typeId ||
            old.name !== item.name || old.itemClass !== item.itemClass ||
            old.quantity !== item.quantity || old.condition !== item.condition ||
            old.usesRemaining !== item.usesRemaining || old.initialUses !== item.initialUses ||
            old.magazine?.count !== item.magazine?.count ||
            old.magazine?.capacity !== item.magazine?.capacity) {
            const next = createSlot(item);
            next.setAttribute("aria-label", item.name);
            if (slot) slot.replaceWith(next);
            else grid.appendChild(next);
            slot = next;
        }
        slot.inventoryItem = item;
        placeGridItem(slot, item);
    }
    for (const slot of remaining.values()) slot.remove();
    viewport.scrollTop = scrollTop;
    viewport.scrollLeft = scrollLeft;
}

function filterStorage(grid, counter) {
    const filter = grid.dataset.filter;
    const slots = grid.querySelectorAll(".grid-item");
    let count = 0;
    for (const slot of slots) {
        const kind = slot.inventoryItem.itemClass;
        const matches = !filter || (filter === "Other"
            ? ["Part", "Loot", "Explosion"].includes(kind) : kind === filter);
        slot.classList.toggle("filtered-out", !matches);
        if (matches) count++;
    }
    counter.textContent = filter ? `Показано ${count} из ${slots.length}` :
        (grid.id === "loot-items" ? `Предметов ${slots.length}` : "");
}

function bindStorageFilters(grid, counter) {
    const group = grid.closest(".storage-window").querySelector(".storage-filters");
    group.addEventListener("click", event => {
        const button = event.target.closest("[data-filter]");
        if (!button) return;
        grid.dataset.filter = grid.dataset.filter === button.dataset.filter ? "" : button.dataset.filter;
        for (const other of group.querySelectorAll("button")) {
            const selected = other.dataset.filter === grid.dataset.filter;
            other.classList.toggle("active", selected);
            other.setAttribute("aria-pressed", String(selected));
        }
        hideTooltip();
        filterStorage(grid, counter);
    });
}

// Keep the rail independent of the offscreen browser's native scrollbar theme.
function attachScrollbar(viewport) {
    const rail = document.createElement("div");
    rail.className = "storage-scrollbar";
    rail.innerHTML = `<button aria-label="Вверх">▲</button>
        <div class="scroll-track"><div class="scroll-thumb"></div></div>
        <button aria-label="Вниз">▼</button>`;
    viewport.after(rail);
    const track = rail.querySelector(".scroll-track");
    const thumb = rail.querySelector(".scroll-thumb");
    const step = () => parseFloat(getComputedStyle(viewport).getPropertyValue("--cell-size")) + 2;
    const maximum = () => viewport.scrollHeight - viewport.clientHeight;
    let offset = null;

    function sync() {
        const max = maximum();
        const height = track.clientHeight;
        const size = max > 0 ? Math.min(height, Math.max(22, height * viewport.clientHeight / viewport.scrollHeight)) : height;
        thumb.style.height = size + "px";
        thumb.style.top = (max > 0 ? viewport.scrollTop * (height - size) / max : 0) + "px";
        rail.classList.toggle("inactive", max <= 0);
    }

    function seek(event) {
        const travel = track.clientHeight - thumb.offsetHeight;
        if (travel > 0) {
            viewport.scrollTop = (event.clientY - track.getBoundingClientRect().top - offset) * maximum() / travel;
        }
    }

    track.addEventListener("pointerdown", event => {
        if (event.button !== 0 || maximum() <= 0) return;
        offset = event.target === thumb ? event.clientY - thumb.getBoundingClientRect().top : thumb.offsetHeight / 2;
        track.setPointerCapture(event.pointerId);
        seek(event);
        event.preventDefault();
    });
    track.addEventListener("pointermove", event => {
        if (offset !== null && track.hasPointerCapture(event.pointerId)) seek(event);
    });
    track.addEventListener("lostpointercapture", () => offset = null);
    rail.firstElementChild.addEventListener("click", () => viewport.scrollTop -= step());
    rail.lastElementChild.addEventListener("click", () => viewport.scrollTop += step());
    viewport.parentElement.addEventListener("wheel", event => {
        if (!viewport.clientHeight || !event.deltaY) return;
        if (event.shiftKey && viewport.scrollWidth > viewport.clientWidth) {
            event.preventDefault();
            viewport.scrollLeft += Math.sign(event.deltaY) * step();
        } else if (maximum() > 0) {
            event.preventDefault();
            viewport.scrollTop += Math.sign(event.deltaY) * step();
        }
    }, {passive: false});
    viewport.addEventListener("scroll", () => {
        hideTooltip();
        sync();
    });
    const observer = new ResizeObserver(sync);
    observer.observe(viewport);
    observer.observe(viewport.firstElementChild);
}

document.querySelectorAll(".storage-scroll").forEach(attachScrollbar);
document.querySelectorAll(".storage-window").forEach(panel => {
    makeMovable(panel, panel.querySelector(".window-header"));
    panel.addEventListener("pointerdown", () => {
        document.querySelector(".storage-window.in-front")?.classList.remove("in-front");
        panel.classList.add("in-front");
    });
});
