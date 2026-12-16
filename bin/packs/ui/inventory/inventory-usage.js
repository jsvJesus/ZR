"use strict";

(function () {
    const hud = createElement(
        "div",
        ""
    );

    hud.id = "item-use-hud";
    hud.hidden = true;

    const name = createElement(
        "div",
        ""
    );

    name.id = "item-use-name";

    const track = createElement(
        "div",
        ""
    );

    track.id = "item-use-track";

    const progress = createElement(
        "div",
        ""
    );

    progress.id = "item-use-progress";

    const cancel = createElement(
        "div",
        "",
        "X — отменить"
    );

    cancel.id = "item-use-cancel";

    track.appendChild(progress);

    hud.append(
        name,
        track,
        cancel
    );

    const notice = createElement(
        "div",
        ""
    );

    notice.id = "item-use-notice";
    notice.hidden = true;

    document.body.append(
        hud,
        notice
    );

    let previousMode = "hud";

    window.updateInventoryUsage = function (state) {
        if (!state) {
            return;
        }

        const open = Boolean(state.open);
        const mode = !open ? "hud" : state.equipmentOpen ? "equipment" : "inventory";

        if (mode !== previousMode) {
            hideTooltip();
            window.cancelInventoryInteraction?.();
            document.body.classList.toggle("inventory-window-open", open);
            document.body.classList.toggle("inventory-only", mode === "inventory");
            elements.bagWindow.hidden = mode !== "inventory";
            elements.gearWindow.hidden = mode !== "equipment";
            previousMode = mode;
            // Switching I ↔ U does not change the inventory revision.
            renderInventory();
        }

        hud.hidden = !state.active;

        if (state.active) {
            const value = Math.max(
                0,
                Math.min(
                    100,
                    Number(state.progress) || 0
                )
            );

            name.textContent =
                `Использование: ${state.name}`;

            progress.style.width = `${value}%`;
        } else {
            progress.style.width = "0%";
        }

        notice.textContent =
            state.notice || "";

        notice.hidden =
            !state.notice || state.active;
    };
})();
