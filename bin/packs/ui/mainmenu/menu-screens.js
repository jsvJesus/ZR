"use strict";

(() => {
    const screens = Object.freeze({
        accountProfile: {
            icon: "friends",
            message: "accountProfileUnavailable"
        },
        skills: {
            icon: "skills",
            message: "skillsUnavailable"
        },
        equipment: {
            icon: "equipment",
            message: "equipmentUnavailable"
        },
        shop: {
            icon: "shop",
            message: "shopUnavailable"
        },
        clan: {
            icon: "clan",
            message: "clanUnavailable"
        },
        workshop: {
            icon: "workshop",
            message: "workshopUnavailable"
        },
        achievements: {
            icon: "achievements",
            message: "achievementsUnavailable"
        },
        systemChat: {
            icon: "chat",
            message: "systemChatUnavailable"
        }
    });

    const states = Object.freeze({
        loading: "screenLoading",
        empty: "screenEmpty",
        error: "screenError",
        unavailable: "dataUnavailable"
    });

    function renderState(
        container,
        translate,
        status,
        message,
        image = "info"
    ) {
        const root = document.createElement("div");

        root.className = "empty-state";
        root.dataset.status = status;
        root.setAttribute("role", "status");

        const icon = document.createElement("img");

        icon.src = `icons/${image}.png`;
        icon.alt = "";

        const text = document.createElement("p");

        text.textContent = translate(
            message || states[status] || states.unavailable
        );

        root.append(icon, text);

        container.replaceChildren(root);

        return root;
    }

    function render(page, container, translate) {
        if (!Object.hasOwn(screens, page)) {
            return false;
        }

        const screen = screens[page];

        renderState(
            container,
            translate,
            "unavailable",
            screen.message,
            screen.icon
        );

        return true;
    }

    window.MainMenuScreens = Object.freeze({
        pages: Object.freeze(Object.keys(screens)),
        render,
        renderState
    });
})();
