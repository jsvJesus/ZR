"use strict";

(() => {
    const byId = id => document.getElementById(id);
    const menu = byId("menu"), form = byId("character-creation"), prompt = byId("character-required"), input = byId("creation-name");
    let state = { language: "en", player: null, characterLoaded: false, characterPending: false };
    let opened = false, draft = null, faction = null, previewTimer = null, submitted = false, lastError = null, previousLanguage = null;
    let submissionRevision = -1;
    let editing = false;
    let activeTab = "face";
    let savedKey = "";
    let savedNotice = false;
    const text = key => window.MainMenuTranslate(state.language, key);
    const localized = value => value?.[state.language] ?? value?.en ?? "";
    const post = message => window.CefSharp?.PostMessage?.(message);
    const keyOf = value => value
        ? [
            value.factionId,
            value.torsoType,
            value.legsType,
            value.bootsType,
            value.torsoColor,
            value.legsColor,
            value.bootsColor,
            value.hairType,
            value.beardType,
            value.mustacheType,
            value.hairColor,
            value.faceShape,
            value.skinColor,
            value.eyeColor
        ].join(":")
        : "";
    const normalizedName = () => input.value.trim().normalize("NFKC");
    const validName = () => /^\p{L}[\p{L}\p{N}_-]{2,23}$/u.test(normalizedName());
    const errorText = code => text(`creationError_${code || "unavailable"}`);

    function node(tag, className, content) {
        const result = document.createElement(tag);
        if (className) result.className = className;
        if (content !== undefined) result.textContent = content;
        return result;
    }
    function selectTab(tab) {
        if (tab !== "face" &&
            tab !== "clothing") {
            return;
        }

        activeTab = tab;

        const face = tab === "face";

        byId("appearance-face-panel").hidden =
            !face;

        byId("appearance-clothing-panel").hidden =
            face;

        const faceButton =
            byId("appearance-tab-face");

        const clothingButton =
            byId("appearance-tab-clothing");

        faceButton.classList.toggle(
            "is-active",
            face
        );

        clothingButton.classList.toggle(
            "is-active",
            !face
        );

        faceButton.setAttribute(
            "aria-pressed",
            String(face)
        );

        clothingButton.setAttribute(
            "aria-pressed",
            String(!face)
        );
    }
    function previewNow() {
        clearTimeout(previewTimer);

        previewTimer = null;

        if (!opened ||
            !draft ||
            !state.connected ||
            !state.characterLoaded ||
            state.characterPending ||
            (editing && !state.player) ||
            (!editing && state.player)) {
            return;
        }

        post(
            "menu:preview:" +
            JSON.stringify(draft)
        );

        refreshStatus();
    }
    function changedAppearance() {
        if (state.characterPending ||
            submitted) {
            return;
        }

        savedNotice = false;
        lastError = null;

        clearTimeout(previewTimer);

        previewTimer =
            setTimeout(previewNow, 140);

        refreshStatus();
    }
    function applyPreset(preset) {
        draft = {
            name: input.value,

            factionId: faction.id,

            torsoType: preset.torsoType,
            legsType: preset.legsType,
            bootsType: preset.bootsType,

            torsoColor: preset.torsoColor,
            legsColor: preset.legsColor,
            bootsColor: preset.bootsColor,

            hairType: draft?.hairType ?? 0,
            beardType: draft?.beardType ?? 0,
            mustacheType: draft?.mustacheType ?? 0,

            hairColor: draft?.hairColor
                ?? state.faceCatalog?.defaultHairColor
                ?? "534a40",

            faceShape: draft?.faceShape
                ?? state.faceCatalog.details.defaultShape,

            skinColor: draft?.skinColor
                ?? state.faceCatalog.details.defaultColor,

            eyeColor: draft?.eyeColor
                ?? state.faceCatalog.details.defaultColor
        };

        renderClothing();
        renderFace();
        changedAppearance();
    }
    function chooseFaction(next) {
        if (editing ||
            state.characterPending ||
            submitted ||
            !next?.availableAtCreation ||
            !next.presets?.length) {
            return;
        }

        faction = next;

        applyPreset(
            faction.presets[0]
        );

        renderFactions();
    }
    function renderFactions() {
        const list =
            byId("creation-factions");

        list.replaceChildren();

        for (const item of state.creationCatalog ?? []) {
            if (editing &&
                item.id !== faction?.id) {
                continue;
            }

            if (!editing &&
                !item.availableAtCreation) {
                continue;
            }

            const button = node(
                "button",
                "creation-faction"
            );

            button.type = "button";

            const active =
                item.id === faction?.id;

            button.classList.toggle(
                "is-active",
                active
            );

            button.setAttribute(
                "aria-pressed",
                String(active)
            );

            button.disabled =
                editing ||
                state.characterPending ||
                submitted;

            const logo =
                window.MainMenuFactions.createLogo(
                    node,
                    item.id,
                    "creation-faction-logo"
                );

            const name = node(
                "span",
                "creation-faction-name",
                localized(item.name)
            );

            button.append(
                logo,
                name
            );

            button.addEventListener("click", () => {
                chooseFaction(item);
            });

            list.append(button);
        }

        byId("creation-faction-description").textContent =
            localized(faction?.description);

        byId("creation-faction-style").textContent =
            localized(faction?.style);
    }
    function readClothingStyle(value) {
        const parts = String(value ?? "").split("+");

        return {
            color: parts[0] ?? "",
            camouflage: parts[1] ?? ""
        };
    }
    function writeClothingStyle(color, camouflage) {
        return camouflage
            ? `${color}+${camouflage}`
            : color;
    }
    function readShapeValue(index) {
        const offset = index * 2;

        return Number(
            draft.faceShape.slice(
                offset,
                offset + 2
            )
        );
    }
    function writeShapeValue(index, value) {
        if (!Number.isInteger(value) ||
            value < 0 ||
            value > 99) {
            return;
        }

        const offset = index * 2;

        const encoded =
            String(value).padStart(2, "0");

        draft.faceShape =
            draft.faceShape.slice(0, offset) +
            encoded +
            draft.faceShape.slice(offset + 2);
    }
    function renderShapeControls() {
        const container =
            byId("creation-face-shape");

        container.replaceChildren();

        const details =
            state.faceCatalog?.details;

        if (!draft || !details) {
            return;
        }

        for (const control of details.controls) {
            const row = node(
                "label",
                "face-shape-control"
            );

            const label = node(
                "span",
                "face-shape-label",
                text(control.label)
            );

            const value = readShapeValue(
                control.index
            );

            const output = node(
                "span",
                "face-shape-value",
                formatShapeValue(
                    value,
                    control.neutral
                )
            );

            const slider = node(
                "input"
            );

            slider.type = "range";

            slider.min = "0";
            slider.max = "99";
            slider.step = "1";

            slider.value = String(value);

            slider.dataset.shapeIndex =
                String(control.index);

            slider.setAttribute(
                "aria-label",
                text(control.label)
            );

            slider.addEventListener("input", () => {
                if (state.characterPending ||
                    submitted) {
                    return;
                }

                const next = Number(
                    slider.value
                );

                writeShapeValue(
                    control.index,
                    next
                );

                output.textContent =
                    formatShapeValue(
                        next,
                        control.neutral
                    );

                changedAppearance();
            });

            row.append(
                label,
                output,
                slider
            );

            container.append(row);
        }
    }
    function formatShapeValue(value, neutral) {
        const offset =
            value - neutral;

        return offset > 0
            ? `+${offset}`
            : String(offset);
    }
    function renderDetailColors(
        containerId,
        colors,
        property
    ) {
        const container =
            byId(containerId);

        container.replaceChildren();

        const defaultColor =
            state.faceCatalog.details.defaultColor;

        for (const color of colors) {
            const original =
                color === defaultColor;

            const button = node(
                "button",
                "creation-swatch"
            );

            button.type = "button";

            button.dataset.colorId = color;

            button.classList.toggle(
                "face-color-default",
                original
            );

            if (!original) {
                button.style.setProperty(
                    "--swatch",
                    `#${color}`
                );
            }

            const name = original
                ? text("originalColor")
                : `#${color}`;

            button.title = name;

            button.setAttribute(
                "aria-label",
                name
            );

            const active =
                draft[property] === color;

            button.classList.toggle(
                "is-active",
                active
            );

            button.setAttribute(
                "aria-pressed",
                String(active)
            );

            button.addEventListener("click", () => {
                if (state.characterPending ||
                    submitted) {
                    return;
                }

                draft[property] = color;

                renderDetailColors(
                    containerId,
                    colors,
                    property
                );

                changedAppearance();

                byId(containerId)
                    .querySelector(
                        `[data-color-id="${color}"]`
                    )?.focus();
            });

            container.append(button);
        }
    }
    function renderFaceDetails() {
        const details =
            state.faceCatalog?.details;

        if (!draft || !details) {
            return;
        }

        renderShapeControls();

        renderDetailColors(
            "creation-skin-colors",
            details.skinColors,
            "skinColor"
        );

        renderDetailColors(
            "creation-eye-colors",
            details.eyeColors,
            "eyeColor"
        );
    }
    function resetFaceShape() {
        if (!draft ||
            !state.faceCatalog?.details ||
            state.characterPending ||
            submitted) {
            return;
        }

        draft.faceShape =
            state.faceCatalog.details.defaultShape;

        renderShapeControls();

        changedAppearance();
    }
    function renderFace() {
        if (!draft || !state.faceCatalog) {
            return;
        }

        const catalog =
            state.faceCatalog;

        renderFaceOptions(
            "creation-hair",
            catalog.hair,
            "hairType"
        );

        renderFaceOptions(
            "creation-beard",
            catalog.beards,
            "beardType"
        );

        renderFaceOptions(
            "creation-mustache",
            catalog.mustaches,
            "mustacheType"
        );

        renderHairColors();

        renderFaceDetails();
    }
    function renderFaceOptions(
        containerId,
        options,
        property
    ) {
        const container = byId(containerId);

        container.replaceChildren();

        for (const option of options ?? []) {
            const button = node(
                "button",
                "creation-item",
                localized(option.name)
            );

            button.type = "button";

            button.dataset.typeId =
                String(option.typeId);

            const active =
                draft[property] === option.typeId;

            button.classList.toggle(
                "is-active",
                active
            );

            button.setAttribute(
                "aria-pressed",
                String(active)
            );

            button.addEventListener("click", () => {
                if (state.characterPending || submitted) {
                    return;
                }

                draft[property] = option.typeId;

                renderFace();
                changedAppearance();

                byId(containerId)
                    .querySelector(
                        `[data-type-id="${option.typeId}"]`
                    )?.focus();
            });

            container.append(button);
        }
    }
    function renderHairColors() {
        const container = byId(
            "creation-hair-colors"
        );

        container.replaceChildren();

        for (const color of state.faceCatalog.hairColors ?? []) {
            const button = node(
                "button",
                "creation-swatch"
            );

            button.type = "button";

            button.dataset.colorId = color;

            button.style.setProperty(
                "--swatch",
                `#${color}`
            );

            button.title = `#${color}`;

            button.setAttribute(
                "aria-label",
                `#${color}`
            );

            const active =
                draft.hairColor === color;

            button.classList.toggle(
                "is-active",
                active
            );

            button.setAttribute(
                "aria-pressed",
                String(active)
            );

            button.addEventListener("click", () => {
                if (state.characterPending || submitted) {
                    return;
                }

                draft.hairColor = color;

                renderHairColors();
                changedAppearance();

                byId("creation-hair-colors")
                    .querySelector(
                        `[data-color-id="${color}"]`
                    )?.focus();
            });

            container.append(button);
        }
    }
    function randomFace() {
        if (!draft ||
            !state.faceCatalog?.details ||
            state.characterPending ||
            submitted) {
            return;
        }

        const catalog =
            state.faceCatalog;

        const details =
            catalog.details;

        const randomItem = items =>
            items[
                Math.floor(
                    Math.random() * items.length
                )
                ];

        draft.hairType =
            randomItem(catalog.hair).typeId;

        draft.beardType =
            randomItem(catalog.beards).typeId;

        draft.mustacheType =
            randomItem(catalog.mustaches).typeId;

        draft.hairColor =
            randomItem(catalog.hairColors);

        draft.skinColor =
            randomItem(
                details.skinColors.filter(
                    color => color !== details.defaultColor
                )
            );

        draft.eyeColor =
            randomItem(
                details.eyeColors.filter(
                    color => color !== details.defaultColor
                )
            );

        draft.faceShape =
            details.controls
                .map(control => {
                    const random =
                        (Math.random() + Math.random()) / 2;

                    const value =
                        control.neutral === 0
                            ? Math.round(random * 60)
                            : Math.round(20 + random * 59);

                    return String(value)
                        .padStart(2, "0");
                })
                .join("");

        renderFace();

        changedAppearance();
    }
    function renderClothing() {
        if (!draft || !faction) {
            return;
        }

        const busy = state.characterPending || submitted;

        const presets = byId("creation-presets");
        presets.replaceChildren();

        for (const preset of faction.presets) {
            const button = node(
                "button",
                "small-button",
                localized(preset.name)
            );

            button.type = "button";
            button.disabled = busy;

            button.addEventListener("click", () => {
                applyPreset(preset);
            });

            presets.append(button);
        }

        const slots = [
            ["torso", faction.torsos],
            ["legs", faction.legs],
            ["boots", faction.boots]
        ];

        for (const [slot, choices] of slots) {
            const typeKey = `${slot}Type`;
            const colorKey = `${slot}Color`;

            const list = byId(`creation-${slot}`);
            list.replaceChildren();

            for (const choice of choices) {
                const button = node(
                    "button",
                    "creation-item",
                    localized(choice.name)
                );

                button.type = "button";
                button.disabled = busy;
                button.dataset.typeId = String(choice.typeId);

                const active =
                    draft[typeKey] === choice.typeId;

                button.classList.toggle(
                    "is-active",
                    active
                );

                button.setAttribute(
                    "aria-pressed",
                    String(active)
                );

                button.addEventListener("click", () => {
                    const appearance =
                        readClothingStyle(draft[colorKey]);

                    draft[typeKey] = choice.typeId;

                    const allowed =
                        choice.camouflages ?? [];

                    if (!allowed.some(
                        item => item.id === appearance.camouflage
                    )) {
                        appearance.camouflage = "";
                    }

                    if (!faction.colors.some(
                        item => item.id === appearance.color
                    )) {
                        appearance.color = faction.colors[0].id;
                    }

                    draft[colorKey] = writeClothingStyle(
                        appearance.color,
                        appearance.camouflage
                    );

                    renderClothing();
                    changedAppearance();

                    byId(`creation-${slot}`)
                        .querySelector(
                            `[data-type-id="${choice.typeId}"]`
                        )?.focus();
                });

                list.append(button);
            }

            const appearance =
                readClothingStyle(draft[colorKey]);

            const colors = byId(`creation-${slot}-colors`);
            colors.replaceChildren();

            for (const color of faction.colors) {
                const button = node(
                    "button",
                    "creation-swatch"
                );

                button.type = "button";
                button.disabled = busy;
                button.dataset.colorId = color.id;

                button.style.setProperty(
                    "--swatch",
                    color.hex
                );

                button.title = localized(color.name);

                button.setAttribute(
                    "aria-label",
                    localized(color.name)
                );

                const active =
                    appearance.color === color.id;

                button.classList.toggle(
                    "is-active",
                    active
                );

                button.setAttribute(
                    "aria-pressed",
                    String(active)
                );

                button.addEventListener("click", () => {
                    const current =
                        readClothingStyle(draft[colorKey]);

                    draft[colorKey] = writeClothingStyle(
                        color.id,
                        current.camouflage
                    );

                    renderClothing();
                    changedAppearance();

                    byId(`creation-${slot}-colors`)
                        .querySelector(
                            `[data-color-id="${color.id}"]`
                        )?.focus();
                });

                colors.append(button);
            }

            const selectedItem = choices.find(
                item => item.typeId === draft[typeKey]
            );

            const camouflages =
                selectedItem?.camouflages ?? [];

            if (camouflages.length === 0) {
                continue;
            }

            const camouflagePanel = node(
                "div",
                "creation-camouflage-panel"
            );

            const title = node(
                "span",
                "creation-camouflage-title",
                text("camouflage")
            );

            const camouflageList = node(
                "div",
                "creation-camouflage-options"
            );

            const options = [
                {
                    id: "",
                    name: {
                        en: "No camouflage",
                        ru: "Без камуфляжа"
                    }
                },
                ...camouflages
            ];

            for (const camouflage of options) {
                const button = node(
                    "button",
                    "creation-camouflage",
                    localized(camouflage.name)
                );

                button.type = "button";
                button.disabled = busy;
                button.dataset.camouflageId = camouflage.id;

                const active =
                    appearance.camouflage === camouflage.id;

                button.classList.toggle(
                    "is-active",
                    active
                );

                button.setAttribute(
                    "aria-pressed",
                    String(active)
                );

                button.addEventListener("click", () => {
                    const current =
                        readClothingStyle(draft[colorKey]);

                    draft[colorKey] = writeClothingStyle(
                        current.color,
                        camouflage.id
                    );

                    renderClothing();
                    changedAppearance();

                    byId(`creation-${slot}-colors`)
                        .querySelector(
                            `[data-camouflage-id="${camouflage.id}"]`
                        )?.focus();
                });

                camouflageList.append(button);
            }

            camouflagePanel.append(
                title,
                camouflageList
            );

            colors.append(camouflagePanel);
        }
    }
    function loadSavedDraft() {
        const profile =
            state.appearanceProfile;

        if (!profile) {
            return false;
        }

        faction = (state.creationCatalog ?? [])
            .find(item =>
                item.id === profile.factionId
            );

        if (!faction) {
            return false;
        }

        draft = {
            name: profile.name,

            factionId: profile.factionId,

            torsoType: profile.torsoType,
            legsType: profile.legsType,
            bootsType: profile.bootsType,

            torsoColor: profile.torsoColor,
            legsColor: profile.legsColor,
            bootsColor: profile.bootsColor,

            hairType: profile.hairType,
            beardType: profile.beardType,
            mustacheType: profile.mustacheType,
            hairColor: profile.hairColor,

            faceShape: profile.faceShape,
            skinColor: profile.skinColor,
            eyeColor: profile.eyeColor
        };

        input.value = draft.name;

        savedKey = keyOf(draft);

        return true;
    }
    function renderEditorMode() {
        form.dataset.mode =
            editing ? "edit" : "create";

        byId("appearance-editor-title").textContent =
            text(
                editing
                    ? "appearance"
                    : "characterCreation"
            );

        byId("appearance-faction-title").textContent =
            text(
                editing
                    ? "appearanceCurrentFaction"
                    : "chooseFaction"
            );

        byId("creation-name-hint").hidden =
            editing;

        byId("reset-character-appearance").hidden =
            !editing;
    }
    function refreshStatus() {
        const busy =
            state.characterPending ||
            submitted;

        input.disabled =
            busy || editing;

        byId("creation-outfit-fields").disabled =
            busy ||
            !state.characterLoaded;

        byId("creation-face-fields").disabled =
            busy ||
            !state.characterLoaded ||
            !state.faceCatalog;

        byId("cancel-character-creation").disabled =
            busy;

        byId("reset-character-appearance").disabled =
            busy ||
            !state.characterLoaded ||
            !draft ||
            savedKey === keyOf(draft);

        for (const button of
            form.querySelectorAll(".creation-faction")) {
            button.disabled =
                busy || editing;
        }

        for (const button of
            form.querySelectorAll(".creation-presets button")) {
            button.disabled = busy;
        }

        const previewReady =
            draft &&
            state.previewKey === keyOf(draft) &&
            !state.previewBusy &&
            !state.previewError &&
            !previewTimer;

        const changed =
            !editing ||
            savedKey !== keyOf(draft);

        const submit =
            byId("submit-character-creation");

        submit.disabled =
            busy ||
            !state.connected ||
            !state.characterLoaded ||
            !validName() ||
            !previewReady ||
            !changed;

        submit.textContent = text(
            editing
                ? busy
                    ? "appearanceSaving"
                    : "appearanceSave"
                : busy
                    ? "creatingCharacter"
                    : "createCharacter"
        );

        const status =
            byId("creation-preview-status");

        status.textContent = text(
            state.previewError
                ? "previewUnavailable"
                : savedNotice && previewReady
                    ? "appearanceSaved"
                    : previewReady
                        ? "previewReady"
                        : "previewLoading"
        );

        const error =
            state.previewError || lastError;

        byId("creation-error").hidden =
            !error;

        byId("creation-error").textContent =
            error
                ? errorText(error)
                : "";

        byId("retry-character-preview").hidden =
            !state.previewError;

        byId("retry-character-preview").disabled =
            busy;

        byId("creation-refresh-profile").hidden =
            state.characterLoaded ||
            state.characterPending;

        byId("creation-refresh-profile").disabled =
            busy;
    }
    function open() {
        const starterFaction =
            state.creationCatalog?.find(
                item =>
                    item.availableAtCreation &&
                    item.presets?.length
            );

        if (state.player ||
            !state.characterLoaded ||
            state.characterPending ||
            !starterFaction ||
            !state.faceCatalog) {
            return;
        }

        editing = false;
        opened = true;

        savedNotice = false;
        savedKey = "";

        prompt.hidden = true;
        form.hidden = false;

        menu.classList.add("creation-open");

        renderEditorMode();

        if (!draft ||
            !faction?.availableAtCreation) {
            chooseFaction(starterFaction);
        } else {
            renderFactions();
            renderClothing();
            renderFace();

            previewNow();
        }

        selectTab("face");

        refreshStatus();

        input.focus();
    }
    function openEditor() {
        if (opened && editing) {
            return true;
        }

        if (!state.player ||
            !state.appearanceProfile ||
            !state.connected ||
            !state.characterLoaded ||
            state.characterPending ||
            !state.faceCatalog) {
            return false;
        }

        if (!loadSavedDraft()) {
            return false;
        }

        editing = true;
        opened = true;

        submitted = false;
        savedNotice = false;
        lastError = null;

        prompt.hidden = true;
        form.hidden = false;

        menu.classList.add("creation-open");

        renderEditorMode();

        renderFactions();
        renderClothing();
        renderFace();

        selectTab("face");

        previewNow();

        refreshStatus();

        return true;
    }
    function close(
        accepted = false,
        navigate = true
    ) {
        if (!accepted &&
            (state.characterPending || submitted)) {
            return false;
        }

        const wasEditing = editing;

        opened = false;
        editing = false;

        submitted = false;
        savedNotice = false;

        clearTimeout(previewTimer);

        previewTimer = null;

        form.hidden = true;

        menu.classList.remove("creation-open");

        if (!accepted || wasEditing) {
            post("menu:clearPreview");
        }

        if (wasEditing || accepted) {
            draft = null;
            faction = null;
            savedKey = "";
        }

        prompt.hidden = !!state.player;

        if (wasEditing && navigate) {
            window.menuBack();
        }

        return true;
    }
    function resetAppearance() {
        if (!editing ||
            state.characterPending ||
            submitted ||
            !state.characterLoaded ||
            !loadSavedDraft()) {
            return;
        }

        savedNotice = false;
        lastError = null;

        renderFactions();
        renderClothing();
        renderFace();

        changedAppearance();
    }
    function leaveEditor() {
        if (opened && editing) {
            close(false, false);
        }
    }
    // Обработчики
    byId("start-character-creation").addEventListener("click", open);
    byId("cancel-character-creation").addEventListener("click", () => close());
    byId("retry-character-profile").addEventListener("click", () => post("menu:refreshCharacter"));
    byId("creation-refresh-profile").addEventListener("click", () => post("menu:refreshCharacter"));
    byId("retry-character-preview").addEventListener("click", previewNow);
    byId("random-character-face").addEventListener("click", randomFace);
    byId("appearance-tab-face").addEventListener("click", () => {selectTab("face");});
    byId("appearance-tab-clothing").addEventListener("click", () => {selectTab("clothing");});
    byId("reset-character-appearance").addEventListener("click", resetAppearance);
    byId("reset-face-shape").addEventListener("click", resetFaceShape);
    input.addEventListener("input", () => { if (draft) draft.name = input.value; lastError = null; refreshStatus(); });
    form.addEventListener("submit", event => {
        event.preventDefault();

        if (byId("submit-character-creation").disabled ||
            !draft) {
            return;
        }

        draft.name =
            editing
                ? state.appearanceProfile.name
                : normalizedName();

        submitted = true;

        savedNotice = false;

        submissionRevision =
            state.characterRevision ?? 0;

        const command =
            editing
                ? "menu:saveAppearance:"
                : "menu:create:";

        post(
            command +
            JSON.stringify(draft)
        );

        refreshStatus();
    });
    window.MainMenuCharacterCreation = {
        open,
        close,
        openEditor,
        leaveEditor,

        get isOpen() {
            return opened;
        },

        get isBusy() {
            return opened &&
                (state.characterPending || submitted);
        },

        update(data) {
            const wasPending =
                state.characterPending;

            const languageChanged =
                previousLanguage !== data.language;

            const revisionChanged =
                state.characterRevision !==
                data.characterRevision;

            const submissionCompleted =
                submitted &&
                !data.characterPending &&
                (
                    data.characterRevision >
                    submissionRevision ||
                    data.previewError ||
                    data.error
                );

            state = data;

            previousLanguage =
                state.language;

            if (revisionChanged &&
                !state.characterPending) {
                lastError =
                    state.characterError;
            }

            if (submissionCompleted) {
                submitted = false;

                if (editing &&
                    !state.characterError &&
                    !state.previewError &&
                    !state.error &&
                    state.appearanceProfile &&
                    keyOf(state.appearanceProfile) ===
                    keyOf(draft)) {
                    savedKey =
                        keyOf(state.appearanceProfile);

                    savedNotice = true;
                }
            }

            if (wasPending &&
                !state.characterPending) {
                submitted = false;
            }

            if (state.error ||
                !state.connected ||
                (editing && !state.player)) {
                if (opened) {
                    close(true, false);
                }
            }

            if (!editing &&
                state.player &&
                opened) {
                close(true, false);
            }

            if (editing &&
                state.characterLoaded &&
                !state.characterPending &&
                state.appearanceProfile) {
                savedKey =
                    keyOf(state.appearanceProfile);
            }

            menu.classList.toggle(
                "requires-character",
                !state.player
            );

            prompt.hidden =
                !!state.player || opened;

            byId("character-required-title").textContent =
                text(
                    state.characterLoaded
                        ? "characterRequiredTitle"
                        : "loadingCharacter"
                );

            byId("character-required-message").textContent =
                text(
                    state.characterLoaded
                        ? "characterRequiredMessage"
                        : "loadingCharacterMessage"
                );

            byId("start-character-creation").disabled =
                !state.connected ||
                !state.characterLoaded ||
                state.characterPending;

            byId("start-character-creation").hidden =
                !state.characterLoaded;

            byId("retry-character-profile").hidden =
                state.characterLoaded ||
                state.characterPending ||
                !state.characterError;

            byId("retry-character-profile").disabled =
                !state.connected ||
                state.characterPending;

            byId("character-load-error").hidden =
                !state.characterError;

            byId("character-load-error").textContent =
                state.characterError
                    ? errorText(state.characterError)
                    : "";

            if (opened) {
                if (languageChanged) {
                    renderEditorMode();
                    renderFactions();
                    renderClothing();
                    renderFace();
                }

                refreshStatus();
            }
        }
    };
})();
