"use strict";

(() => {
    const frame =
        document.getElementById("interaction-frame");

    const name =
        document.getElementById("interaction-name");

    const action =
        document.getElementById("interaction-action");

    const label =
        document.getElementById("interaction-label");

    const progress =
        document.getElementById("interaction-progress");

    const fill =
        document.getElementById("interaction-progress-fill");

    const value =
        document.getElementById("interaction-progress-value");

    window.updateInteraction = function (state) {
        if (!state) {
            frame.hidden = true;

            return;
        }

        frame.hidden = false;

        name.textContent = state.name || "";

        action.hidden =
            state.searching || !state.action;

        label.textContent =
            state.action || "";

        progress.hidden = !state.searching;

        if (state.searching) {
            const amount = Math.max(
                0,
                Math.min(
                    1,
                    Number(state.progress) || 0
                )
            );

            name.textContent =
                `${state.action}: ${state.name}`;

            fill.style.transform =
                `scaleX(${amount})`;

            value.textContent =
                `${Math.floor(amount * 100)}%`;
        }
    };
})();
