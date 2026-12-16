"use strict";

(() => {
    const panel = document.getElementById("loot-panel");
    const title = document.getElementById("loot-title");
    const grid = document.getElementById("loot-items");
    const empty = document.getElementById("loot-empty");
    const count = document.getElementById("loot-count");
    const takeAll = document.getElementById("loot-take-all");
    const filters = document.getElementById("loot-filters");
    const inventoryFilters = document.getElementById("inventory-filters");
    for (const button of inventoryFilters.children) filters.appendChild(button.cloneNode(true));
    bindStorageFilters(grid, count);

    let currentLoot = null;
    let lastClick = null;

    function take(id) {
        if (!currentLoot) return;
        lastClick = null;
        hideTooltip();
        window.requestLootAction?.("takeLoot", id, currentLoot.id, currentLoot.revision);
    }

    function createLootItem(item) {
        const cell = createElement("button", "slot grid-item loot-item");
        cell.type = "button";
        renderItem(cell, item);
        // The Win32 host forwards each click to the offscreen browser separately.
        cell.addEventListener("click", () => {
            const now = performance.now();
            if (lastClick?.id === item.id && now - lastClick.time <= 400) take(item.id);
            else lastClick = {id: item.id, time: now};
        });
        cell.addEventListener("contextmenu", event => {
            event.preventDefault();
            take(item.id);
        });
        return cell;
    }

    takeAll.addEventListener("click", () => {
        if (!currentLoot?.items.length) return;
        window.requestLootAction?.("takeAllLoot", currentLoot.id, currentLoot.id, currentLoot.revision);
    });

    window.updateLoot = snapshot => {
        const changed = currentLoot?.id !== snapshot?.id;
        currentLoot = snapshot;
        lastClick = null;
        panel.hidden = !snapshot;
        if (!snapshot) {
            grid.replaceChildren();
            delete grid.dataset.layout;
            return;
        }

        if (changed) {
            grid.parentElement.scrollTop = 0;
            grid.parentElement.scrollLeft = 0;
            panel.classList.add("in-front");
            document.getElementById("inventory-window").classList.remove("in-front");
        }
        filters.hidden = !snapshot.items.some(item => item.itemClass);
        if (changed || filters.hidden) {
            grid.dataset.filter = "";
            for (const button of filters.children) {
                button.classList.remove("active");
                button.setAttribute("aria-pressed", "false");
            }
        }
        title.textContent = snapshot.name;
        const columns = snapshot.columns;
        let rows = 8;
        for (const item of snapshot.items) {
            item.instanceId = item.id;
            rows = Math.max(rows, item.position.y + gridShape(item).height);
        }
        renderStorageGrid(grid, snapshot.items, columns, rows * columns, rows * columns, createLootItem);
        filterStorage(grid, count);
        empty.hidden = snapshot.items.length > 0;
        takeAll.disabled = !snapshot.items.length;
    };
})();
