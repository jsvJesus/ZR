"use strict";

(() => {
    const byId = id => document.getElementById(id);
    const menu = byId("menu");
    const pagePanel = byId("page-panel");
    const pageContent = byId("page-content");
    const exitDialog = byId("exit-dialog");
    const connectionError = byId("connection-error");
    const pages = new Set(["home", "appearance", "play", "faction", "battlePass", "tasks", "topUp", "friends", "globalChat", "clanChat", "notifications"]);
    const categories = ["daily", "weekly", "faction"];
    const modes = [
        { id: "extraction", title: "Extraction", description: "extractionDescription", icon: "radiation" },
        { id: "dm", title: "DM", description: "dmDescription", icon: "skull" },
        { id: "cft", title: "CFT", description: "cftDescription", icon: "clan" }
    ];
    let state = { language: "en", connected: false, onlinePlayers: null, player: null, error: null };
    let currentPage = "home";
    let currentCategory = "daily";
    let selectedMode = "extraction";
    let ready = false;
    let connectionLost = false;
    let returnFocus = null;

    const translate = key => window.MainMenuTranslate(state.language, key);
    const number = value => typeof value === "number" && Number.isFinite(value) && value >= 0 ? value : null;
    const format = value => number(value) === null ? "—" : value.toLocaleString(state.language === "ru" ? "ru-RU" : "en-US");
    const pair = (value, total) => `${format(value)} / ${format(total)}`;
    const hasClan = () => typeof state.player?.clanName === "string" && state.player.clanName.trim().length > 0;

    function postMessage(message) {
        if (typeof window.CefSharp?.PostMessage === "function") {
            window.CefSharp.PostMessage(message);
        }
    }

    function element(tag, className, text) {
        const node = document.createElement(tag);
        if (className) node.className = className;
        if (text !== undefined) node.textContent = text;
        return node;
    }

    function icon(name) {
        const image = element("img");
        image.src = `icons/${name}.png`;
        image.alt = "";
        return image;
    }

    function applyLocalization() {
        document.documentElement.lang = state.language;
        document.querySelectorAll("[data-t]").forEach(node => {
            node.textContent = translate(node.dataset.t);
        });
        document.querySelectorAll("[data-label]").forEach(node => {
            const label = translate(node.dataset.label);
            node.setAttribute("aria-label", label);
            node.title = label;
        });
    }

    function initializeIcons() {
        document.querySelectorAll("[data-icon]").forEach(node => {
            const name = node.dataset.icon;
            node.style.setProperty("--icon", `url("icons/${name}.png")`);
            node.style.setProperty("--icon-active", `url("icons/${name}_active.png")`);
        });
    }

    function progress(trackId, fillId, value, total) {
        const track = byId(trackId);
        const known = number(value) !== null && number(total) !== null && total > 0;
        const percent = known ? Math.min(100, value / total * 100) : 0;
        byId(fillId).style.width = `${percent}%`;
        if (known) track.setAttribute("aria-valuenow", String(Math.round(percent)));
        else track.removeAttribute("aria-valuenow");
        track.setAttribute("aria-valuetext", known ? pair(value, total) : translate("dataUnavailable"));
    }

    function renderPlayer() {
        const player = state.player;
        byId("character-name").textContent = player?.name || translate(
            state.connected && state.characterLoaded
                ? "noCharacter"
                : "profileUnavailable"
        );
        byId("character-name").title = byId("character-name").textContent;
        byId("character-level").textContent = `${translate("level")} ${format(player?.level)}`;
        byId("experience-value").textContent = pair(player?.experience, player?.experienceRequired);
        progress("experience-track", "experience-fill", player?.experience, player?.experienceRequired);
        byId("silver-value").textContent = format(player?.silver);
        byId("gold-value").textContent = format(player?.gold);
        byId("silver-value").title = `${translate("silver")}: ${format(player?.silver)}`;
        byId("gold-value").title = `${translate("gold")}: ${format(player?.gold)}`;
        byId("scrap-value").textContent = format(player?.scrap);

        const faction = player?.faction;
        byId("faction-name").textContent = faction?.name || translate("noFaction");
        byId("faction-name").title = byId("faction-name").textContent;
        byId("faction-rank").textContent = faction?.rank || translate("rankUnknown");
        byId("faction-rank").title = byId("faction-rank").textContent;
        const stage = Number.isInteger(faction?.stage) && faction.stage >= 1 && faction.stage <= 7 ? faction.stage : null;
        byId("faction-stage").textContent = `${format(stage)} / 7`;
        byId("faction-stages").setAttribute("aria-label", `${translate("factionStage")}: ${format(stage)} / 7`);
        byId("faction-stages").querySelectorAll("i").forEach((node, index) => node.classList.toggle("is-complete", stage !== null && index < stage));
        byId("prestige-value").textContent = pair(faction?.prestige, faction?.prestigeRequired);
        byId("prestige-value").title = translate("prestige");

        const pass = player?.battlePass;
        byId("pass-level").textContent = `${translate("level")} ${format(pass?.level)}`;
        byId("pass-experience").textContent = pair(pass?.experience, pass?.experienceRequired);
        progress("pass-track", "pass-fill", pass?.experience, pass?.experienceRequired);
        byId("current-task").textContent = player?.tasks ? player.tasks.currentTask || translate("noCurrentTask") : translate("tasksUnavailable");
        categories.forEach(category => {
            byId(`${category}-completed`).textContent = format(player?.tasks?.[`${category}Completed`]);
        });

        const clanChat = byId("clan-chat-button");
        clanChat.disabled = !hasClan();
        clanChat.title = hasClan() ? state.player.clanName : translate("clanRequired");
        clanChat.setAttribute("aria-label", hasClan() ? `${translate("clanChat")}: ${state.player.clanName}` : translate("clanRequired"));
    }

    function renderOnlineCount() {
        const counter = document.querySelector(".online-counter");
        const count = byId("online-count");
        const label = counter.querySelector("[data-t]");

        count.textContent = state.connected
            ? format(state.onlinePlayers)
            : "";

        count.hidden = !state.connected;

        label.textContent = state.connected
            ? translate("online")
            : state.connecting
                ? translate("serverConnecting")
                : translate("serverOffline");

        counter.classList.toggle("is-online", state.connected);
        counter.classList.toggle("is-connecting", state.connecting);
        counter.classList.toggle(
            "is-offline",
            !state.connected && !state.connecting
        );
    }

    function emptyState(message, image = "info") {
        const container = element("div", "empty-state");
        container.append(icon(image), element("p", null, translate(message)));
        pageContent.append(container);
        return container;
    }

    function renderModes() {
        pageContent.append(element("p", "section-intro", translate("modeIntro")));
        const grid = element("div", "mode-grid");
        modes.forEach((mode, index) => {
            const card = element("button", "mode-card");
            card.dataset.mode = mode.id;
            card.append(element("span", "mode-number", `0${index + 1}`), icon(mode.icon), element("strong", null, mode.title), element("p", null, translate(mode.description)));
            grid.append(card);
        });
        const status = element("p", "mode-status");
        status.id = "mode-status";
        status.setAttribute("role", "status");
        pageContent.append(grid, status);
        renderModeSelection();
    }

    function renderModeSelection() {
        pageContent.querySelectorAll("[data-mode]").forEach(card => {
            const active = card.dataset.mode === selectedMode;
            card.classList.toggle("is-active", active);
            card.setAttribute("aria-pressed", String(active));
        });
        const mode = modes.find(item => item.id === selectedMode);
        byId("mode-status").textContent = `${mode.title} · ${translate("serversUnavailable")}`;
    }

    function renderAppearance() {
        pageContent.append(element("p", "section-intro", translate("appearanceIntro")));
        const grid = element("div", "appearance-grid");
        [
            ["changeAvatar", "friends", "avatarUnavailable"],
            ["customization", "equipment", "customizationUnavailable"],
            ["buyCustomization", "shop", "cosmeticsUnavailable"]
        ].forEach(([title, image, description]) => {
            const card = element("section", "appearance-card");
            const button = element("button", "small-button", translate(title));
            button.disabled = true;
            card.append(icon(image), element("h2", null, translate(title)), element("p", null, translate(description)), button);
            grid.append(card);
        });
        pageContent.append(grid);
    }

    function renderPage() {
        const home = currentPage === "home";
        menu.classList.toggle("page-open", !home);
        pagePanel.hidden = home;
        byId("battle-pass-panel").hidden = !home;
        byId("tasks-panel").hidden = !home;
        document.querySelectorAll("[data-page]").forEach(button => {
            const active = button.dataset.page === currentPage;
            button.classList.toggle("is-active", active);
            button.setAttribute("aria-pressed", String(active));
        });
        pageContent.replaceChildren();
        if (home) return;
        byId("page-title").textContent = translate(currentPage === "tasks" ? `${currentCategory}Tasks` : currentPage);
        switch (currentPage) {
            case "play": renderModes(); break;
            case "appearance": renderAppearance(); break;
            case "tasks": {
                const summary = element("div", "task-summary");
                summary.append(element("strong", null, format(state.player?.tasks?.[`${currentCategory}Completed`])), element("span", null, translate("completedTasks")));
                pageContent.append(summary);
                emptyState("taskHistoryUnavailable", "achievements");
                break;
            }
            case "battlePass": emptyState("battlePassUnavailable", "rank"); break;
            case "topUp": emptyState("topUpUnavailable", "shop"); break;
            case "faction": emptyState("factionUnavailable", "shield"); break;
            case "friends": {
                const content = emptyState("friendsUnavailable", "friends");
                const button = element("button", "small-button", translate("addFriend"));
                button.disabled = true;
                content.append(button);
                break;
            }
            case "notifications": emptyState("notificationsUnavailable", "notifications"); break;
            default: emptyState("chatUnavailable", "chat"); break;
        }
    }

    function openPage(page) {
        if (
            connectionLost ||
            !state.connected ||
            !state.player ||
            !pages.has(page) ||
            (page === "clanChat" && !hasClan())
        ) {
            return;
        }

        currentPage = page;

        renderPage();
    }

    function setModal(active) {
        Array.from(menu.children).forEach(node => {
            if (!node.classList.contains("modal")) node.inert = active;
        });
    }

    function requestExit() {
        if (connectionLost || !exitDialog.hidden) return;
        returnFocus = document.activeElement;
        exitDialog.hidden = false;
        setModal(true);
        exitDialog.querySelector('[data-action="cancelExit"]').focus();
    }

    function cancelExit() {
        exitDialog.hidden = true;
        setModal(false);
        if (returnFocus?.isConnected) returnFocus.focus();
    }

    function showConnectionLost(message) {
        const first = !connectionLost;
        connectionLost = true;
        exitDialog.hidden = true;
        byId("connection-error-message").textContent = message || translate("connectionError");
        connectionError.hidden = false;
        setModal(true);
        if (first) connectionError.querySelector("button").focus();
    }

    function goBack() {
        if (connectionLost) return;
        if (!exitDialog.hidden) cancelExit();
        else if (window.MainMenuCharacterCreation.isOpen) window.MainMenuCharacterCreation.close();
        else if (currentPage !== "home") openPage("home");
        else requestExit();
    }

    document.addEventListener("click", event => {
        const button = event.target.closest("button");
        if (!button || button.disabled) return;
        if (connectionLost) {
            if (connectionError.contains(button) && button.dataset.action === "confirmExit") postMessage("menu:exit");
            return;
        }
        if (!exitDialog.hidden && !exitDialog.contains(button)) return;
        if (button.dataset.page) {
            openPage(currentPage === button.dataset.page ? "home" : button.dataset.page);
        } else if (categories.includes(button.dataset.taskCategory)) {
            currentCategory = button.dataset.taskCategory;
            openPage("tasks");
        } else if (modes.some(mode => mode.id === button.dataset.mode)) {
            selectedMode = button.dataset.mode;
            renderModeSelection();
        } else {
            switch (button.dataset.action) {
                case "exit": requestExit(); break;
                case "cancelExit": cancelExit(); break;
                case "confirmExit": if (!exitDialog.hidden) postMessage("menu:exit"); break;
                case "back": openPage("home"); break;
                case "returnLauncher":
                    if (!state.connected && !state.connecting) {
                        postMessage("menu:returnLauncher");
                    }
                    break;
            }
        }
    });
    document.addEventListener("contextmenu", event => event.preventDefault());

    window.updateMainMenu = function (data) {
        if (!data || typeof data !== "object") {
            return;
        }

        const language = data.language === "ru" ? "ru" : "en";
        const languageChanged = state.language !== language;
        const player = data.player ?? null;

        const playerChanged =
            JSON.stringify(state.player) !== JSON.stringify(player);

        const connected = data.connected === true;
        const connecting = data.connecting === true;

        const connectionChanged =
            state.connected !== connected ||
            state.connecting !== connecting;

        const characterLoadedChanged =
            state.characterLoaded !== (data.characterLoaded === true);

        state = {
            language,
            connected,
            connecting,
            onlinePlayers: number(data.onlinePlayers),
            player,
            characterLoaded: data.characterLoaded === true,
            characterPending: data.characterPending === true,
            characterError: data.characterError ?? null,
            previewBusy: data.previewBusy === true,
            previewError: data.previewError ?? null,
            previewKey: data.previewKey ?? null,
            characterRevision: data.characterRevision ?? 0,
            creationCatalog: data.creationCatalog ?? [],
            connectionNotice: data.connectionNotice ?? null,
            error: data.error ?? null
        };

        if (!ready || languageChanged) {
            applyLocalization();
        }

        if (!hasClan() && currentPage === "clanChat") {
            currentPage = "home";
        }

        if (!state.connected || !state.player) {
            currentPage = "home";
        }

        if (
            !ready ||
            languageChanged ||
            playerChanged ||
            connectionChanged ||
            characterLoadedChanged
        ) {
            renderPlayer();
            renderPage();
        }

        renderOnlineCount();

        document.querySelectorAll("[data-page]").forEach(button => {
            button.disabled =
                !state.connected ||
                !state.player ||
                (button.dataset.page === "clanChat" && !hasClan());
        });

        window.MainMenuCharacterCreation.update(state);

        if (state.error !== null) {
            showConnectionLost(state.error);
        }

        if (!ready) {
            ready = true;

            document.body.classList.add("ready");

            postMessage("menu:ready");
        }
    };

    window.menuBack = goBack;
    initializeIcons();
    applyLocalization();
    renderPlayer();
    renderPage();
    renderOnlineCount();
    window.MainMenuCharacterCreation.update(state);
})();
