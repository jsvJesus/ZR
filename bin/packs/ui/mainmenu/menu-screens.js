"use strict";

(() => {
    const unavailable = Object.freeze({
        skills: "skillsUnavailable",
        equipment: "equipmentUnavailable",
        shop: "shopUnavailable",
        clan: "clanUnavailable",
        workshop: "workshopUnavailable",
        achievements: "achievementsUnavailable"
    });
    const pages = Object.freeze(["accountProfile", "play", "faction", "battlePass", "tasks", "topUp", "exchange", ...Object.keys(unavailable)]);
    const mounted = new Map();
    let host = null;

    function details(root, context, heading, fields, message) {
        const { element, translate } = context;
        const section = element("section", "screen-details");
        section.append(element("h2", null, translate(heading)));
        const list = element("dl", "detail-list");
        const outputs = new Map();
        for (const [label, key] of fields) {
            const value = element("dd");
            list.append(element("dt", null, translate(label)), value);
            outputs.set(key, value);
        }
        section.append(list);
        if (message) section.append(element("p", "screen-note", translate(message)));
        root.append(section);
        return next => {
            const player = next.state.player;
            const role = ["rolePlayer", "roleModerator", "roleAdmin"][next.state.accountAccess?.role];
            const values = {
                name: player?.name || next.translate("noCharacter"),
                level: next.format(player?.level),
                experience: next.pair(player?.experience, player?.experienceRequired),
                faction: player?.faction?.name || next.translate("noFaction"),
                factionRank: player?.faction?.rank || next.translate("rankUnknown"),
                prestige: next.pair(player?.faction?.prestige, player?.faction?.prestigeRequired),
                stage: next.format(player?.faction?.stage),
                role: role ? next.translate(role) : next.translate("dataUnavailable"),
                silver: next.format(player?.silver),
                gold: next.format(player?.gold),
                passLevel: next.format(player?.battlePass?.level),
                passExperience: next.pair(player?.battlePass?.experience, player?.battlePass?.experienceRequired),
                tasks: next.format(player?.tasks?.[next.category + "Completed"])
            };
            for (const [key, node] of outputs) node.textContent = values[key] ?? "—";
        };
    }

    function play(root, context) {
        const { element, translate } = context;
        const layout = element("div", "play-screen-layout");
        const selector = element("aside", "mode-selector");
        const artwork = element("img", "mode-poster");
        artwork.src = "flash/reference-play.png";
        artwork.alt = "";
        selector.append(artwork);
        selector.append(element("h2", null, translate("matchSettings")));
        for (const mode of context.modes) {
            const button = element("button", "mode-option");
            button.dataset.mode = mode.id;
            button.append(element("strong", null, mode.title), element("span", null, translate(mode.description)));
            selector.append(button);
        }
        const servers = element("section", "server-screen");
        const title = element("h2");
        const description = element("p", "section-intro");
        const status = element("p", "server-status", translate("serversUnavailable"));
        status.setAttribute("role", "status");
        const action = element("button", "action-button", translate("play"));
        action.disabled = true;
        servers.append(title, description, status, action);
        layout.append(selector, servers);
        root.append(layout);
        return next => {
            const mode = next.modes.find(value => value.id === next.selectedMode);
            title.textContent = mode.title;
            description.textContent = next.translate(mode.description);
            root.querySelectorAll("[data-mode]").forEach(button => {
                const active = button.dataset.mode === mode.id;
                button.classList.toggle("is-active", active);
                button.setAttribute("aria-pressed", String(active));
            });
        };
    }

    function create(page, root, context) {
        if (page === "play") return play(root, context);
        if (page === "topUp" || page === "exchange") return window.MainMenuWallet.render(page, root, context);
        if (page === "accountProfile") {
            const update = details(root, context, "accountProfile", [
                ["characterName", "name"], ["level", "level"], ["experience", "experience"],
                ["faction", "faction"], ["accountRole", "role"], ["silver", "silver"], ["gold", "gold"]
            ]);
            const refresh = context.element("button", "small-button", context.translate("refreshProfile"));
            refresh.dataset.action = "refreshProfile";
            root.firstElementChild.append(refresh);
            return update;
        }
        if (page === "faction") return details(root, context, "faction", [
            ["faction", "faction"], ["factionStage", "stage"], ["factionRank", "factionRank"], ["prestigeShort", "prestige"]
        ], "factionUnavailable");
        if (page === "battlePass") return details(root, context, "battlePass", [
            ["level", "passLevel"], ["experience", "passExperience"]
        ], "battlePassUnavailable");
        if (page === "tasks") return details(root, context, "tasks", [
            ["completedTasks", "tasks"]
        ], "taskHistoryUnavailable");
        const section = context.element("section", "service-screen");
        section.append(context.element("h2", null, context.translate(page)), context.element("p", "screen-note", context.translate(unavailable[page])));
        root.append(section);
        return () => {};
    }

    function show(page, context) {
        if (!pages.includes(page)) return false;
        host = context.container;
        for (const [key, entry] of mounted) if (key !== page) entry.root.hidden = true;
        let entry = mounted.get(page);
        // Rebuild localized copy only when its language changes, not on every state tick.
        if (entry && entry.language !== context.state.language) {
            entry.root.remove();
            mounted.delete(page);
            entry = null;
        }
        if (!entry) {
            const root = context.element("section", "menu-screen screen-" + page);
            root.id = "screen-" + page;
            root.dataset.screen = page;
            host.append(root);
            entry = { root, update: create(page, root, context), language: context.state.language };
            mounted.set(page, entry);
        }
        entry.update(context);
        entry.root.hidden = false;
        return true;
    }

    function reset() {
        mounted.clear();
        host?.replaceChildren();
    }

    window.MainMenuScreens = Object.freeze({ pages, show, reset });
})();
