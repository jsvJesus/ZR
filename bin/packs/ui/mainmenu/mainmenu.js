"use strict";

(() => {
    const byId = id => document.getElementById(id);
    const menu = byId("menu");
    const pagePanel = byId("page-panel");
    const exitDialog = byId("exit-dialog");
    const connectionError = byId("connection-error");
    const categories = ["daily", "weekly", "faction"];
    const pages = new Set(["home", ...window.MainMenuScreens.pages]);
    let state = { language: "en", connected: false, player: null, accountAccess: null, chatMessages: [], chatRevision: 0, chatSendRevision: 0 };
    let currentPage = "home";
    let currentCategory = "daily";
    let sceneVisible = null;
    let ready = false;
    let connectionLost = false;
    let returnFocus = null;

    const translate = key => window.MainMenuTranslate(state.language, key);
    const number = value => typeof value === "number" && Number.isFinite(value) && value >= 0 ? value : null;
    const format = value => number(value) === null ? "—" : value.toLocaleString(state.language === "ru" ? "ru-RU" : "en-US");
    const pair = (value, total) => format(value) + " / " + format(total);

    function postMessage(message) {
        if (typeof window.CefSharp?.PostMessage === "function") window.CefSharp.PostMessage(message);
    }

    function element(tag, className, text) {
        const node = document.createElement(tag);
        if (className) node.className = className;
        if (text !== undefined) node.textContent = text;
        return node;
    }

    function applyLocalization() {
        document.documentElement.lang = state.language;
        document.querySelectorAll("[data-t]").forEach(node => { node.textContent = translate(node.dataset.t); });
        document.querySelectorAll("[data-label]").forEach(node => {
            const label = translate(node.dataset.label);
            node.setAttribute("aria-label", label);
            node.title = label;
        });
    }

    function progress(trackId, fillId, value, total) {
        const track = byId(trackId);
        const known = number(value) !== null && number(total) !== null && total > 0;
        const percent = known ? Math.min(100, value / total * 100) : 0;
        byId(fillId).style.width = percent + "%";
        if (known) track.setAttribute("aria-valuenow", String(Math.round(percent)));
        else track.removeAttribute("aria-valuenow");
        track.setAttribute("aria-valuetext", known ? pair(value, total) : translate("dataUnavailable"));
    }

    function renderPlayer() {
        const player = state.player;
        byId("character-name").textContent = player?.name || translate("noCharacter");
        byId("character-name").title = byId("character-name").textContent;
        byId("character-level").textContent = format(player?.level);
        byId("experience-value").textContent = pair(player?.experience, player?.experienceRequired);
        progress("experience-track", "experience-fill", player?.experience, player?.experienceRequired);
        for (const key of ["silver", "gold", "scrap"]) {
            const node = byId(key + "-value");
            node.textContent = format(player?.[key]);
            node.title = translate(key === "scrap" ? "parts" : key) + ": " + node.textContent;
        }
        const faction = player?.faction;

        const factionLogo =
            byId("home-faction-logo");

        const logoPath =
            window.MainMenuFactions.logoFor(
                faction?.id
            );

        if (factionLogo.getAttribute("src") !== logoPath) {
            factionLogo.src = logoPath;
        }

        byId("faction-name").textContent =
            faction?.name ||
            translate("noFaction");

        byId("faction-rank").textContent =
            faction?.rank
                ? translate(faction.rank)
                : translate("rankUnknown");

        const maxStage =
            faction?.maxStage ?? 7;

        const stage =
            Number.isInteger(faction?.stage) &&
            faction.stage >= 1 &&
            faction.stage <= maxStage
                ? faction.stage
                : null;

        byId("faction-stage").textContent =
            `${format(stage)} / ${maxStage}`;

        const stageTrack =
            byId("faction-stages");

        stageTrack.setAttribute(
            "aria-label",
            translate("factionStage") +
            ": " +
            format(stage) +
            " / " +
            maxStage
        );

        stageTrack.querySelectorAll("i")
            .forEach((node, index) => {
                node.classList.toggle(
                    "is-complete",
                    stage !== null &&
                    index < stage
                );
            });

        byId("prestige-value").textContent =
            stage === maxStage
                ? translate("factionMaximumRankShort")
                : pair(
                    faction?.prestige,
                    faction?.prestigeRequired
                );
        const pass = player?.battlePass;
        byId("pass-level").textContent = translate("level") + " " + format(pass?.level);
        byId("pass-experience").textContent = pair(pass?.experience, pass?.experienceRequired);
        progress("pass-track", "pass-fill", pass?.experience, pass?.experienceRequired);
        byId("current-task").textContent = player?.tasks ? player.tasks.currentTask || translate("noCurrentTask") : translate("tasksUnavailable");
        for (const category of categories) byId(category + "-completed").textContent = format(player?.tasks?.[category + "Completed"]);
    }

    function context() {
        return {
            container: byId("page-content"), state, translate, format, pair, element,
            category: currentCategory
        };
    }

    function renderPage() {
        const home = currentPage === "home";
        const appearance = currentPage === "appearance";

        const showScene = home || appearance;

        if (sceneVisible !== showScene) {
            postMessage(
                showScene
                    ? "menu:scene:show"
                    : "menu:scene:hide"
            );

            sceneVisible = showScene;
        }

        menu.dataset.screen = currentPage;

        menu.classList.toggle(
            "page-open",
            !home
        );

        pagePanel.hidden =
            home || appearance;

        byId("home-screen").hidden =
            !home || !state.player;

        document.querySelectorAll("[data-page]")
            .forEach(button => {
                const active =
                    button.dataset.page === currentPage;

                button.classList.toggle(
                    "is-active",
                    active
                );

                if (button.classList.contains("nav-button")) {
                    if (active) {
                        button.setAttribute(
                            "aria-current",
                            "page"
                        );
                    } else {
                        button.removeAttribute(
                            "aria-current"
                        );
                    }
                }
            });

        window.MainMenuPlay.update(
            state,
            currentPage
        );

        if (appearance) {
            const opened =
                window.MainMenuCharacterCreation.openEditor();

            if (!opened) {
                pagePanel.hidden = false;

                byId("page-title").textContent =
                    translate("appearance");

                window.MainMenuScreens.show(
                    currentPage,
                    context()
                );
            }

            return;
        }

        window.MainMenuCharacterCreation.leaveEditor();

        if (!home) {
            byId("page-title").textContent =
                translate(
                    currentPage === "tasks"
                        ? currentCategory + "Tasks"
                        : currentPage
                );

            window.MainMenuScreens.show(
                currentPage,
                context()
            );
        }
    }

    function openPage(page) {
        if (connectionLost ||
            !state.player ||
            !pages.has(page)) {
            return;
        }

        if (window.MainMenuCharacterCreation.isBusy) {
            return;
        }

        window.MainMenuSocial.close(false);
        window.MainMenuPlay.close(false);

        currentPage = page;

        renderPage();
    }

    function setModal(active) {
        Array.from(menu.children).forEach(node => { if (!node.classList.contains("modal")) node.inert = active; });
    }

    function requestExit() {
        if (connectionLost || !exitDialog.hidden) return;
        returnFocus = document.activeElement;
        window.MainMenuSocial.close(false);
        window.MainMenuPlay.close(false);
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
        window.MainMenuSocial.close(false);
        window.MainMenuPlay.close(false);
        exitDialog.hidden = true;
        byId("connection-error-message").textContent = message || translate("connectionError");
        connectionError.hidden = false;
        setModal(true);
        if (first) connectionError.querySelector("button").focus();
    }

    function goBack() {
        if (connectionLost) return;
        if (!exitDialog.hidden) cancelExit();
        else if (window.MainMenuSocial.close()) return;
        else if (window.MainMenuPlay.close()) return;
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
        if (button.dataset.page) openPage(button.dataset.page);
        else if (categories.includes(button.dataset.taskCategory)) {
            currentCategory = button.dataset.taskCategory;
            openPage("tasks");
        } else {
            switch (button.dataset.action) {
                case "exit": requestExit(); break;
                case "cancelExit": cancelExit(); break;
                case "confirmExit": if (!exitDialog.hidden) postMessage("menu:exit"); break;
                case "refreshProfile": postMessage("menu:refreshCharacter"); break;
            }
        }
    });
    document.addEventListener("contextmenu", event => event.preventDefault());

    window.updateMainMenu = function (data) {
        if (!data || typeof data !== "object") return;
        const language = data.language === "ru" ? "ru" : "en";
        const languageChanged = state.language !== language;
        const accessChanged = state.accountAccess?.role !== data.accountAccess?.role;
        const player = data.player ?? null;
        const playerChanged = JSON.stringify(state.player) !== JSON.stringify(player);
        if (!player || (state.player?.name && state.player.name !== player.name)) window.MainMenuScreens.reset();
        state = {
            language, player,
            connected: data.connected === true,
            onlinePlayers: number(data.onlinePlayers),
            accountAccess: data.connected === true && !data.error ? data.accountAccess ?? null : null,
            characterLoaded: data.characterLoaded === true,
            characterPending: data.characterPending === true,
            characterError: data.characterError ?? null,
            previewBusy: data.previewBusy === true,
            previewError: data.previewError ?? null,
            previewKey: data.previewKey ?? null,
            characterRevision: data.characterRevision ?? 0,
            creationCatalog: data.creationCatalog ?? [],
            faceCatalog: data.faceCatalog ?? null,
            appearanceProfile: data.appearanceProfile ?? null,
            chatAvailable: data.chatAvailable === true,
            chatMessages: Array.isArray(data.chatMessages) ? data.chatMessages.slice(-100) : [],
            chatRevision: number(data.chatRevision) ?? 0,
            chatSendRevision: number(data.chatSendRevision) ?? 0,
            chatError: data.chatError ?? null,
            friends: Array.isArray(data.friends) ? data.friends : null,
            error: data.error ?? null
        };
        if (!ready || languageChanged) applyLocalization();
        if (!state.player) currentPage = "home";
        window.MainMenuCharacterCreation.update(state);
        if (!ready || languageChanged || playerChanged || accessChanged) {
            renderPlayer();
            renderPage();
        }
        byId("online-count").textContent = state.connected ? format(state.onlinePlayers) : "—";
        document.querySelector(".online-counter").classList.toggle("is-online", state.connected);
        window.MainMenuAccountAccess.update(state);
        window.MainMenuSocial.update(state);
        window.MainMenuPlay.update(state, currentPage);
        document.querySelectorAll("[data-page]").forEach(button => { button.disabled = !state.player; });
        if (state.error !== null) showConnectionLost(state.error);
        if (!ready) {
            ready = true;
            document.body.classList.add("ready");
            postMessage("menu:ready");
        }
    };

    window.menuBack = goBack;
    applyLocalization();
    renderPlayer();
    renderPage();
    window.MainMenuAccountAccess.update(state);
    window.MainMenuSocial.update(state);
    window.MainMenuCharacterCreation.update(state);
})();
