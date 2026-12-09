"use strict";

(() => {
    const byId = id => document.getElementById(id);
    const menu = byId("menu"), form = byId("character-creation"), prompt = byId("character-required"), input = byId("creation-name");
    let state = { language: "en", player: null, characterLoaded: false, characterPending: false };
    let opened = false, draft = null, faction = null, previewTimer = null, submitted = false, lastError = null, previousLanguage = null;
    let submissionRevision = -1;
    const text = key => window.MainMenuTranslate(state.language, key);
    const localized = value => value?.[state.language] ?? value?.en ?? "";
    const post = message => window.CefSharp?.PostMessage?.(message);
    const keyOf = value => value ? [value.factionId, value.torsoType, value.legsType, value.bootsType, value.torsoColor, value.legsColor, value.bootsColor].join(":") : "";
    const normalizedName = () => input.value.trim().normalize("NFKC");
    const validName = () => /^\p{L}[\p{L}\p{N}_-]{2,23}$/u.test(normalizedName());
    const errorText = code => text(`creationError_${code || "unavailable"}`);

    function node(tag, className, content) {
        const result = document.createElement(tag);
        if (className) result.className = className;
        if (content !== undefined) result.textContent = content;
        return result;
    }
    function previewNow() {
        clearTimeout(previewTimer); previewTimer = null;
        if (!opened || !draft || state.player || !state.connected || !state.characterLoaded) return;
        post("menu:preview:" + JSON.stringify(draft));
        refreshStatus();
    }
    function changedAppearance() {
        submitted = false; lastError = null;
        clearTimeout(previewTimer);
        previewTimer = setTimeout(previewNow, 140);
        refreshStatus();
    }
    function applyPreset(preset) {
        draft = { name: input.value, factionId: faction.id, torsoType: preset.torsoType, legsType: preset.legsType, bootsType: preset.bootsType,
            torsoColor: preset.torsoColor, legsColor: preset.legsColor, bootsColor: preset.bootsColor };
        renderClothing(); changedAppearance();
    }
    function chooseFaction(next) {
        faction = next; applyPreset(faction.presets[0]); renderFactions();
    }
    function renderFactions() {
        const list = byId("creation-factions"); list.replaceChildren();
        for (const item of state.creationCatalog ?? []) {
            const button = node("button", "creation-faction", localized(item.name));
            button.type = "button";
            button.classList.toggle("is-active", item.id === faction?.id);
            button.setAttribute("aria-pressed", String(item.id === faction?.id));
            button.disabled = state.characterPending || submitted;
            button.addEventListener("click", () => chooseFaction(item)); list.append(button);
        }
        byId("creation-faction-description").textContent = localized(faction?.description);
        byId("creation-faction-style").textContent = localized(faction?.style);
    }
    function renderClothing() {
        if (!draft || !faction) return;
        const presets = byId("creation-presets"); presets.replaceChildren();
        for (const preset of faction.presets) {
            const button = node("button", "small-button", localized(preset.name)); button.type = "button";
            button.disabled = state.characterPending || submitted;
            button.addEventListener("click", () => applyPreset(preset)); presets.append(button);
        }
        for (const [slot, choices] of [["torso", faction.torsos], ["legs", faction.legs], ["boots", faction.boots]]) {
            const list = byId(`creation-${slot}`); list.replaceChildren();
            for (const choice of choices) {
                const button = node("button", "creation-item", localized(choice.name)); button.type = "button";
                button.dataset.typeId = String(choice.typeId);
                button.setAttribute("aria-pressed", String(draft[`${slot}Type`] === choice.typeId));
                button.classList.toggle("is-active", draft[`${slot}Type`] === choice.typeId);
                button.addEventListener("click", () => {
                    draft[`${slot}Type`] = choice.typeId; renderClothing(); changedAppearance();
                    byId(`creation-${slot}`).querySelector(`[data-type-id="${choice.typeId}"]`).focus();
                });
                list.append(button);
            }
            const colors = byId(`creation-${slot}-colors`); colors.replaceChildren();
            for (const color of faction.colors) {
                const button = node("button", "creation-swatch"); button.type = "button";
                button.dataset.colorId = color.id;
                button.style.setProperty("--swatch", color.hex); button.title = localized(color.name);
                button.setAttribute("aria-label", localized(color.name));
                button.setAttribute("aria-pressed", String(draft[`${slot}Color`] === color.id));
                button.classList.toggle("is-active", draft[`${slot}Color`] === color.id);
                button.addEventListener("click", () => {
                    draft[`${slot}Color`] = color.id; renderClothing(); changedAppearance();
                    byId(`creation-${slot}-colors`).querySelector(`[data-color-id="${color.id}"]`).focus();
                });
                colors.append(button);
            }
        }
    }
    function refreshStatus() {
        const busy = state.characterPending || submitted;
        input.disabled = busy;
        byId("creation-outfit-fields").disabled = busy || !state.characterLoaded;
        byId("cancel-character-creation").disabled = busy;
        for (const button of form.querySelectorAll(".creation-faction, .creation-presets button")) button.disabled = busy;
        const previewReady = draft && state.previewKey === keyOf(draft) && !state.previewBusy && !state.previewError && !previewTimer;
        byId("submit-character-creation").disabled = busy || !state.connected || !state.characterLoaded || !validName() || !previewReady;
        byId("submit-character-creation").textContent = text(busy ? "creatingCharacter" : "createCharacter");
        byId("creation-preview-status").textContent = text(state.previewError ? "previewUnavailable" : previewReady ? "previewReady" : "previewLoading");
        const error = state.previewError || lastError;
        byId("creation-error").hidden = !error;
        byId("creation-error").textContent = error ? errorText(error) : "";
        byId("retry-character-preview").hidden = !state.previewError;
        byId("creation-refresh-profile").hidden = state.characterLoaded || state.characterPending;
        byId("creation-refresh-profile").disabled = state.characterPending;
    }
    function open() {
        if (state.player || !state.characterLoaded || state.characterPending || !state.creationCatalog?.length) return;
        opened = true; prompt.hidden = true; form.hidden = false; menu.classList.add("creation-open");
        if (!draft) chooseFaction(state.creationCatalog[0]);
        else { renderFactions(); renderClothing(); previewNow(); }
        refreshStatus(); input.focus();
    }
    function close(accepted = false) {
        if (!accepted && (state.characterPending || submitted)) return;
        opened = false; clearTimeout(previewTimer); previewTimer = null;
        form.hidden = true; menu.classList.remove("creation-open");
        if (!accepted) post("menu:clearPreview");
        prompt.hidden = !!state.player;
    }
    byId("start-character-creation").addEventListener("click", open);
    byId("cancel-character-creation").addEventListener("click", () => close());
    byId("retry-character-profile").addEventListener("click", () => post("menu:refreshCharacter"));
    byId("creation-refresh-profile").addEventListener("click", () => post("menu:refreshCharacter"));
    byId("retry-character-preview").addEventListener("click", previewNow);
    input.addEventListener("input", () => { if (draft) draft.name = input.value; lastError = null; refreshStatus(); });
    form.addEventListener("submit", event => {
        event.preventDefault();
        if (byId("submit-character-creation").disabled || !draft) return;
        draft.name = normalizedName(); submitted = true; submissionRevision = state.characterRevision ?? 0;
        post("menu:create:" + JSON.stringify(draft)); refreshStatus();
    });
    window.MainMenuCharacterCreation = {
        open, close,
        get isOpen() { return opened; },
        update(data) {
            const wasPending = state.characterPending, languageChanged = previousLanguage !== data.language;
            const revisionChanged = state.characterRevision !== data.characterRevision;
            state = data; previousLanguage = state.language;
            if (revisionChanged && !state.characterPending) lastError = state.characterError;
            if (wasPending && !state.characterPending || state.player || state.error ||
                submitted && state.characterRevision > submissionRevision && !state.characterPending) submitted = false;
            if (state.player && opened) close(true);
            menu.classList.toggle("requires-character", !state.player);
            prompt.hidden = !!state.player || opened;
            byId("character-required-title").textContent = text(state.characterLoaded ? "characterRequiredTitle" : "loadingCharacter");
            byId("character-required-message").textContent = text(state.characterLoaded ? "characterRequiredMessage" : "loadingCharacterMessage");
            byId("start-character-creation").disabled = !state.connected || !state.characterLoaded || state.characterPending;
            byId("start-character-creation").hidden = !state.characterLoaded;
            byId("retry-character-profile").hidden = state.characterLoaded || state.characterPending || !state.characterError;
            byId("retry-character-profile").disabled = !state.connected || state.characterPending;
            byId("character-load-error").hidden = !state.characterError;
            byId("character-load-error").textContent = state.characterError ? errorText(state.characterError) : "";
            if (opened) {
                if (languageChanged) { renderFactions(); renderClothing(); }
                refreshStatus();
            }
        }
    };
})();
