"use strict";

(() => {
    const menu = document.getElementById("menu");

    const pagePanel = document.getElementById("page-panel");
    const pageTitle = document.getElementById("page-title");
    const pageContent = document.getElementById("page-content");

    const squadPanel = document.getElementById("squad-panel");
    const tasksPanel = document.getElementById("tasks-panel");

    const equipmentTabs = document.getElementById("equipment-tabs");

    const serverStatus = document.getElementById("server-status");
    const serverIndicator = document.getElementById("server-indicator");

    const exitDialog = document.getElementById("exit-dialog");

    const connectionError = document.getElementById("connection-error");
    const connectionErrorMessage =
        document.getElementById("connection-error-message");

    const availablePages = new Set([
        "home",
        "settings",
        "characters",
        "skills",
        "equipment",
        "shop",
        "play",
        "clan",
        "workshop",
        "achievements",
        "faction",
        "squad",
        "tasks",
        "friends",
        "globalChat",
        "clanChat",
        "squadChat",
        "notifications"
    ]);

    const availableTabs = new Set([
        "inventory",
        "equipment",
        "storage",
        "customization"
    ]);

    let currentPage = "home";
    let currentTab = "inventory";

    let ready = false;
    let connectionLost = false;

    let state = {
        language: "en",
        connected: false,
        ping: 0,
        itemCount: 0,
        equipmentCount: 0,
        skinCount: 0,
        error: null
    };

    function translate(key) {
        return window.MainMenuTranslate(
            state.language,
            key
        );
    }

    function postMessage(message) {
        if (typeof window.CefSharp?.PostMessage === "function") {
            window.CefSharp.PostMessage(message);
        }
    }

    function applyLocalization() {
        document.documentElement.lang = state.language;

        document.querySelectorAll("[data-t]").forEach(element => {
            element.textContent = translate(
                element.dataset.t
            );
        });

        document.querySelectorAll("[data-label]").forEach(element => {
            const label = translate(
                element.dataset.label
            );

            element.setAttribute("aria-label", label);
            element.title = label;
        });
    }

    function initializeIcons() {
        document.querySelectorAll("[data-icon]").forEach(element => {
            const name = element.dataset.icon;

            element.style.setProperty(
                "--icon",
                `url("icons/${name}.png")`
            );

            element.style.setProperty(
                "--icon-active",
                `url("icons/${name}_active.png")`
            );
        });
    }

    function updateNavigation() {
        document.querySelectorAll("[data-page]").forEach(button => {
            const active =
                button.dataset.page === currentPage;

            button.classList.toggle(
                "is-active",
                active
            );

            button.setAttribute(
                "aria-pressed",
                String(active)
            );
        });

        document.querySelectorAll("[data-tab]").forEach(button => {
            const active =
                button.dataset.tab === currentTab;

            button.classList.toggle(
                "is-active",
                active
            );

            button.setAttribute(
                "aria-pressed",
                String(active)
            );
        });
    }

    function getEquipmentDescription() {
        switch (currentTab) {
            case "inventory":
                return translate("inventoryUnavailable");

            case "equipment":
                return `${translate("equipmentLoaded")}: ${state.equipmentCount}\n` +
                    translate("equipmentUnavailable");

            case "storage":
                return `${translate("itemsLoaded")}: ${state.itemCount}\n` +
                    translate("storageUnavailable");

            case "customization":
                return `${translate("skinsLoaded")}: ${state.skinCount}\n` +
                    translate("customizationUnavailable");

            default:
                return translate("unavailable");
        }
    }

    function getPageDescription() {
        switch (currentPage) {
            case "characters":
                return translate("charactersUnavailable");

            case "equipment":
                return getEquipmentDescription();

            case "play":
                return translate("playUnavailable");

            case "shop":
                return translate("shopUnavailable");

            case "globalChat":
            case "clanChat":
            case "squadChat":
                return translate("chatUnavailable");

            default:
                return translate("unavailable");
        }
    }

    function renderPage() {
        const home = currentPage === "home";

        menu.classList.toggle(
            "page-open",
            !home
        );

        pagePanel.hidden = home;

        squadPanel.hidden = !home;
        tasksPanel.hidden = !home;

        equipmentTabs.hidden =
            currentPage !== "equipment";

        updateNavigation();

        if (home) {
            return;
        }

        pageTitle.textContent =
            translate(currentPage);

        pageContent.textContent =
            getPageDescription();
    }

    function openPage(page) {
        if (connectionLost ||
            !availablePages.has(page)) {
            return;
        }

        currentPage = page;

        renderPage();
    }

    function togglePage(page) {
        openPage(
            currentPage === page
                ? "home"
                : page
        );
    }

    function openTab(tab) {
        if (connectionLost ||
            !availableTabs.has(tab)) {
            return;
        }

        currentTab = tab;

        renderPage();
    }

    function updateServerStatus() {
        if (state.connected) {
            serverStatus.textContent =
                `${translate("serverOnline")}  |  ${state.ping} ${translate("pingUnit")}`;

            serverStatus.style.color = "#a8bd70";

            serverIndicator.classList.add("online");
        } else {
            serverStatus.textContent =
                translate("serverOffline");

            serverStatus.style.color = "#d07d65";

            serverIndicator.classList.remove("online");
        }
    }

    function showConnectionLost(message) {
        connectionLost = true;

        exitDialog.hidden = true;

        connectionErrorMessage.textContent =
            message || translate("connectionError");

        connectionError.hidden = false;
    }

    function requestExit() {
        if (connectionLost) {
            postMessage("menu:exit");
            return;
        }

        exitDialog.hidden = false;
    }

    function cancelExit() {
        exitDialog.hidden = true;
    }

    function goBack() {
        if (connectionLost) {
            return;
        }

        if (!exitDialog.hidden) {
            cancelExit();
            return;
        }

        if (currentPage !== "home") {
            openPage("home");
            return;
        }

        requestExit();
    }

    function handleAction(action) {
        switch (action) {
            case "exit":
                requestExit();
                break;

            case "cancelExit":
                cancelExit();
                break;

            case "confirmExit":
                postMessage("menu:exit");
                break;

            case "back":
                openPage("home");
                break;
        }
    }

    document.addEventListener("click", event => {
        const button = event.target.closest("button");

        if (!button || button.disabled) {
            return;
        }

        if (connectionLost) {
            if (button.dataset.action === "confirmExit") {
                postMessage("menu:exit");
            }

            return;
        }

        if (!exitDialog.hidden &&
            !exitDialog.contains(button)) {
            return;
        }

        if (button.dataset.page) {
            togglePage(button.dataset.page);
            return;
        }

        if (button.dataset.tab) {
            openTab(button.dataset.tab);
            return;
        }

        if (button.dataset.action) {
            handleAction(button.dataset.action);
        }
    });

    document.addEventListener("contextmenu", event => {
        event.preventDefault();
    });

    window.updateMainMenu = function (data) {
        if (!data || typeof data !== "object") {
            return;
        }

        const nextLanguage =
            data.language === "ru" ? "ru" : "en";

        const languageChanged =
            state.language !== nextLanguage;

        const resourcesChanged =
            state.itemCount !== data.itemCount ||
            state.equipmentCount !== data.equipmentCount ||
            state.skinCount !== data.skinCount;

        state = {
            language: nextLanguage,
            connected: data.connected === true,
            ping: Math.max(0, Number(data.ping) || 0),
            itemCount: Number(data.itemCount) || 0,
            equipmentCount: Number(data.equipmentCount) || 0,
            skinCount: Number(data.skinCount) || 0,
            error: data.error ?? null
        };

        if (!ready || languageChanged) {
            applyLocalization();
        }

        if (!ready ||
            languageChanged ||
            resourcesChanged) {
            renderPage();
        }

        updateServerStatus();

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
    renderPage();
    updateServerStatus();
})();
