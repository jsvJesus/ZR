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

    window.updateInventoryUsage = function (state) {
        if (!state) return;

        const bagOpen = Boolean(state.open);
        const gearOpen = Boolean(state.equipmentOpen);
        const visibilityChanged = bagOpen !== !elements.bagWindow.hidden ||
            gearOpen !== !elements.gearWindow.hidden;
        if (visibilityChanged || activeCharacterTab !== state.equipmentTab) {
            hideTooltip();
            window.cancelInventoryInteraction?.();
            document.body.classList.toggle("inventory-window-open", state.hasInteractiveWidgets);
            elements.bagWindow.hidden = !bagOpen;
            elements.gearWindow.hidden = !gearOpen;
            setCharacterTab(state.equipmentTab);
            renderInventory();
            scheduleWidgetLayout();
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
