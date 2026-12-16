"use strict";

(() => {
    const panel =
        document.getElementById("loot-panel");

    const title =
        document.getElementById("loot-title");

    const items =
        document.getElementById("loot-items");

    const empty =
        document.getElementById("loot-empty");

    const count =
        document.getElementById("loot-count");

    const takeAll =
        document.getElementById("loot-take-all");

    let currentLoot = null;

    function applyTexture(name, value) {
        if (!value) {
            panel.style.removeProperty(name);

            return;
        }

        panel.style.setProperty(
            name,
            `url("${value}")`
        );
    }

    function createLootItem(item) {
        const cell =
            document.createElement("button");

        cell.type = "button";

        cell.className = "loot-item";

        cell.title = item.name;
        placeGridItem(cell, item);

        cell.setAttribute(
            "aria-label",
            item.name
        );

        if (item.icon) {
            const icon =
                document.createElement("img");

            icon.className =
                "loot-item-icon";

            icon.src = item.icon;

            icon.draggable = false;

            cell.appendChild(icon);
        }

        if (item.quantity > 1) {
            const quantity =
                document.createElement("span");

            quantity.className =
                "loot-item-quantity";

            quantity.textContent =
                String(item.quantity);

            cell.appendChild(quantity);
        }

        if (item.condition != null) {
            const condition =
                document.createElement("div");

            condition.className =
                "loot-item-condition";

            const fill =
                document.createElement("div");

            fill.className =
                "loot-item-condition-fill";

            fill.style.width =
                `${Math.max(
                    0,
                    Math.min(100, item.condition)
                )}%`;

            condition.appendChild(fill);

            cell.appendChild(condition);
        }

        cell.addEventListener("dblclick", event => {
            event.stopPropagation();

            if (!currentLoot) {
                return;
            }

            window.requestLootAction?.(
                "takeLoot",
                item.id,
                currentLoot.id, currentLoot.revision
            );
        });

        cell.addEventListener("contextmenu", event => {
            event.preventDefault();

            event.stopPropagation();

            if (!currentLoot) {
                return;
            }

            window.requestLootAction?.(
                "takeLoot",
                item.id,
                currentLoot.id, currentLoot.revision
            );
        });

        return cell;
    }

    takeAll.addEventListener("click", () => {
        if (!currentLoot ||
            currentLoot.items.length === 0) {
            return;
        }

        window.requestLootAction?.(
            "takeAllLoot",
            currentLoot.id,
            currentLoot.id, currentLoot.revision
        );
    });

    window.updateLoot = function (snapshot) {
        currentLoot = snapshot;

        panel.hidden = !snapshot;

        items.replaceChildren();

        if (!snapshot) {
            return;
        }

        title.textContent = snapshot.name;

        applyTexture(
            "--loot-cell",
            snapshot.textures?.cell
        );

        applyTexture(
            "--loot-button",
            snapshot.textures?.button
        );

        applyTexture(
            "--loot-button-hover",
            snapshot.textures?.buttonHover
        );

        applyTexture(
            "--loot-divider",
            snapshot.textures?.divider
        );

        if (snapshot.textures?.frame) {
            panel.style.borderImage =
                `url("${snapshot.textures.frame}") 33% stretch`;
        } else {
            panel.style.borderImage = "";
        }

        const size = Math.floor((282 - 4 * (snapshot.columns - 1)) / snapshot.columns);
        items.style.gridTemplateColumns = `repeat(${snapshot.columns}, ${size}px)`;
        items.style.gridAutoRows = size + "px";
        for (const item of snapshot.items) {
            items.appendChild(
                createLootItem(item)
            );
        }

        empty.hidden =
            snapshot.items.length > 0;

        takeAll.disabled =
            snapshot.items.length === 0;

        count.textContent =
            `Предметов: ${snapshot.items.length}`;
    };
})();
