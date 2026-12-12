"use strict";

(() => {
    const byId = id => document.getElementById(id);
    const panel = byId("play-settings");
    const toggle = document.querySelector('[data-action="togglePlaySettings"]');
    const modes = Object.freeze([
        { id: "extraction", title: "Extraction" },
        { id: "dm", title: "DM" },
        { id: "cft", title: "CFT" }
    ]);
    const selected = new Set(modes.map(mode => mode.id));
    let state = { language: "en", connected: false, player: null };
    let home = true;
    const translate = key => window.MainMenuTranslate(state.language, key);

    function status(message = "") {
        byId("play-status").textContent = message;
        byId("play-status").hidden = !message;
    }

    function close(restoreFocus = true) {
        if (panel.hidden) return false;
        panel.hidden = true;
        toggle.setAttribute("aria-expanded", "false");
        if (restoreFocus && !toggle.disabled) toggle.focus();
        return true;
    }

    function open() {
        if (!home || !state.player || state.error) return;
        window.MainMenuSocial?.close(false);
        panel.hidden = false;
        toggle.setAttribute("aria-expanded", "true");
        panel.querySelector('input[type="checkbox"]')?.focus({ preventScroll: true });
    }

    function renderOptions() {
        const group = byId("play-modes");
        group.replaceChildren();
        for (const mode of modes) {
            const label = document.createElement("label");
            const input = document.createElement("input");
            input.type = "checkbox";
            input.value = mode.id;
            input.checked = selected.has(mode.id);
            const text = document.createElement("span");
            text.textContent = mode.title;
            label.append(input, text);
            group.append(label);
        }
    }

    function update(next, page = "home") {
        const accountChanged = state.player?.name !== next.player?.name;
        state = next;
        home = page === "home";
        if (!home || !state.player || state.error) close(false);
        if (accountChanged) status();
        toggle.disabled = !home || !state.player;
        byId("play-start").disabled = !home || !state.player || !state.connected || !selected.size;
        const level = state.player?.level;
        byId("play-level").textContent = typeof level === "number" && Number.isFinite(level) && level >= 0 ? String(level) : "—";
        const selection = modes.filter(mode => selected.has(mode.id)).map(mode => mode.title).join(", ");
        toggle.title = translate("matchSettings") + (selection ? ": " + selection : "");
        byId("play-start").title = selection || translate("selectPlayMode");
    }

    byId("play-modes").addEventListener("change", event => {
        const input = event.target.closest('input[type="checkbox"]');
        if (!input || !modes.some(mode => mode.id === input.value)) return;
        if (input.checked) selected.add(input.value);
        else selected.delete(input.value);
        status(selected.size ? "" : translate("selectPlayMode"));
        update(state, home ? "home" : "screen");
    });

    document.addEventListener("click", event => {
        const button = event.target.closest("button");
        if (button?.disabled) return;
        if (button?.dataset.action === "togglePlaySettings") {
            if (!close(false)) open();
            return;
        }
        if (button?.dataset.action === "startPlay") {
            // This revision is the selection UI only, as requested; no queue is simulated.
            if (panel.hidden) open();
            else close(false);
            return;
        }
        if (!event.target.closest(".play-settings-card, .play-dock")) close(false);
    });

    renderOptions();
    window.MainMenuPlay = Object.freeze({ update, close, get isOpen() { return !panel.hidden; } });
})();
