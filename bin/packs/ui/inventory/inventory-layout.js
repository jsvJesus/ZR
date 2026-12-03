"use strict";

const mainEquipmentLayout = [
    {
        id: 105,
        name: "Шлем",
        icon: "helmet",
        x: 10,
        y: 37,
        width: 100,
        height: 146,
        modules: 3
    },
    {
        id: 126,
        name: "Броня",
        icon: "armor",
        x: 326,
        y: 37,
        width: 100,
        height: 146,
        modules: 3
    },
    {
        id: 121,
        name: "Перчатки",
        icon: "hands",
        x: 10,
        y: 191,
        width: 100,
        height: 94
    },
    {
        id: 127,
        name: "Рюкзак",
        icon: "backpack",
        x: 326,
        y: 191,
        width: 100,
        height: 94
    },
    {
        id: 52,
        name: "Пистолет [3]",
        icon: "secondary",
        x: 10,
        y: 295,
        width: 100,
        height: 94
    },
    {
        id: null,
        name: "Нож [B]",
        x: 326,
        y: 295,
        width: 100,
        height: 94
    },
    {
        id: 50,
        name: "Основное оружие [1]",
        icon: "primary",
        x: 15,
        y: 401,
        width: 406,
        height: 56
    },
    {
        id: 51,
        name: "Вторичное оружие [2]",
        icon: "primary",
        x: 15,
        y: 462,
        width: 406,
        height: 56
    }
];

let activeGamePage = "inventory";

function createLockedModule() {
    const module = createElement(
        "div",
        "module-slot"
    );

    module.title = "Слот модуля пока недоступен";

    if (textures.locked) {
        module.appendChild(
            createImage(textures.locked, "")
        );
    } else {
        module.appendChild(
            createElement("span", "", "×")
        );
    }

    return module;
}

function createEquipmentBlock(definition) {
    const block = createElement(
        "div",
        "gear-block"
    );

    block.style.left = `${definition.x}px`;
    block.style.top = `${definition.y}px`;
    block.style.width = `${definition.width}px`;
    block.style.height = `${definition.height}px`;

    const caption = createElement("div", "gear-caption");
    const binding = definition.name.match(/ \[([123B])\]$/);
    caption.textContent = definition.name.replace(/ \[[123B]\]$/, "");
    if (binding) {
        caption.appendChild(createElement("kbd", "", binding[1]));
        block.dataset.weapon = binding[1];
    }
    block.appendChild(caption);

    const slot = createElement(
        "div",
        "slot equipment-slot"
    );

    if (definition.id !== null) {
        slot.dataset.container = "equipment";
        slot.dataset.slotId = definition.id;

        const item =
            inventory.combatEquipment?.[definition.id];

        if (item) {
            renderItem(slot, item);
        } else {
            renderEmptySlot(slot, definition);
        }
    } else {
        slot.classList.add("gear-locked");

        slot.appendChild(
            createElement(
                "span",
                "slot-label",
                "Недоступно"
            )
        );
    }

    block.appendChild(slot);

    if (definition.modules) {
        block.classList.add("has-modules");

        const modules = createElement(
            "div",
            "gear-modules"
        );

        for (let index = 0;
             index < definition.modules;
             index++) {
            modules.appendChild(
                createLockedModule()
            );
        }

        block.appendChild(modules);
    }

    return block;
}

function renderExtraEquipment() {
    const panel =
        document.getElementById("extra-equipment");

    const container =
        document.getElementById("extra-equipment-slots");

    container.replaceChildren();

    const mainIds = new Set(
        mainEquipmentLayout
            .filter(definition => definition.id !== null)
            .map(definition => definition.id)
    );

    const availableIds = new Set();

    Object.keys(
        inventory.combatEquipment || {}
    ).forEach(id => {
        availableIds.add(Number(id));
    });

    inventory.backpack.forEach(item => {
        if (item.wearableCategory !== "Equipment") {
            return;
        }

        item.allowedSlots.forEach(id => {
            availableIds.add(id);
        });
    });

    const definitions = [
        ...equipmentSlots,
        ...additionalClothingSlots
    ];

    availableIds.forEach(id => {
        if (mainIds.has(id) || id >= 1101) {
            return;
        }

        const definition =
            definitions.find(item => item.id === id) ||
            {
                id: id,
                name: `Слот ${id}`
            };

        const slot = createElement(
            "div",
            "slot"
        );

        slot.dataset.container = "equipment";
        slot.dataset.slotId = id;

        const item =
            inventory.combatEquipment?.[id];

        if (item) {
            renderItem(slot, item);
        } else {
            renderEmptySlot(slot, definition);
        }

        container.appendChild(slot);
    });

    panel.hidden =
        container.children.length === 0;
}

renderEquipment = function () {
    elements.equipment.replaceChildren();

    mainEquipmentLayout.forEach(definition => {
        elements.equipment.appendChild(
            createEquipmentBlock(definition)
        );
    });

    renderExtraEquipment();
};

renderQuickSlots = function () {
    elements.quickSlots.replaceChildren();

    inventory.quickSlots.forEach((item, index) => {
        const slot = createElement(
            "div",
            "slot quick-slot"
        );

        slot.dataset.container = "quick";
        slot.dataset.slotIndex = index;

        slot.appendChild(
            createElement(
                "span",
                "quick-slot-number",
                quickSlotKeys[index] || ""
            )
        );

        if (item) {
            renderItem(slot, item);
        }

        elements.quickSlots.appendChild(slot);
    });
};

function renderWardrobe() {
    const wardrobe =
        document.getElementById("wardrobe");

    wardrobe.replaceChildren();

    const groups = [
        {
            id: "Jacket",
            title: "Куртка"
        },
        {
            id: "Pants",
            title: "Штаны"
        },
        {
            id: "Shoes",
            title: "Обувь"
        }
    ];

    const selectedSkins = new Set(
        inventory.selectedSkinIds || []
    );

    groups.forEach(group => {
        const variants =
            (inventory.appearanceOptions || [])
                .filter(item => item.group === group.id);

        const selectedIndex = variants.findIndex(
            item => selectedSkins.has(item.skinId)
        );

        const selected =
            variants[selectedIndex];

        const card = createElement(
            "div",
            "wardrobe-card"
        );

        card.appendChild(
            createElement(
                "div",
                "wardrobe-title",
                group.title
            )
        );

        const selector = createElement(
            "div",
            "wardrobe-selector"
        );

        const previous = createElement(
            "button",
            "",
            "‹"
        );

        const next = createElement(
            "button",
            "",
            "›"
        );

        const selection = createElement(
            "div",
            "wardrobe-selection"
        );

        if (selected?.icon) {
            selection.appendChild(createImage(selected.icon, "wardrobe-icon"));
        }

        selection.appendChild(
            createElement(
                "div",
                "",
                selected?.name || "Не выбрано"
            )
        );

        selection.appendChild(
            createElement(
                "div",
                "wardrobe-counter",
                variants.length > 0
                    ? selectedIndex >= 0
                        ? `${selectedIndex + 1} / ${variants.length}`
                        : `Доступно: ${variants.length}`
                    : "Нет доступных вариантов"
            )
        );

        function selectVariant(direction) {
            if (variants.length === 0) {
                return;
            }

            let index;

            if (selectedIndex < 0) {
                index = direction > 0
                    ? 0
                    : variants.length - 1;
            } else {
                index = (
                    selectedIndex +
                    direction +
                    variants.length
                ) % variants.length;
            }

            window.requestAppearance?.(
                variants[index].skinId
            );
        }

        previous.disabled =
            variants.length <= 1;

        next.disabled =
            variants.length <= 1;

        previous.addEventListener(
            "click",
            () => selectVariant(-1)
        );

        next.addEventListener(
            "click",
            () => selectVariant(1)
        );

        selector.append(
            previous,
            selection,
            next
        );

        card.appendChild(selector);
        wardrobe.appendChild(card);
    });

    wardrobe.appendChild(
        createElement(
            "div",
            "wardrobe-note",
            "Изменение внешнего вида не влияет на вес, защиту и вместимость инвентаря."
        )
    );
}

function setGamePage(page) {
    activeGamePage = page;

    const customization =
        page === "customization";

    window.CefSharp?.PostMessage(
        customization
            ? "preview-layout:customization"
            : "preview-layout:inventory"
    );

    document.body.classList.toggle(
        "customization-open",
        customization
    );

    document.getElementById("wardrobe").hidden =
        !customization;

    document.getElementById("inventory-title").textContent =
        customization
            ? "Внешний вид"
            : "Инвентарь игрока";

    document.getElementById("character-title").textContent =
        customization
            ? "Кастомизация персонажа"
            : "Экипировка игрока";

    document.querySelectorAll("[data-page]").forEach(button => {
        button.setAttribute("aria-pressed", String(button.dataset.page === page));
        button.classList.toggle(
            "active",
            button.dataset.page === page
        );
    });

    hideTooltip();

    window.cancelInventoryInteraction?.();

    if (inventory && customization) {
        renderWardrobe();
    }
}

document.querySelectorAll("[data-page]").forEach(button => {
    button.addEventListener("click", () => {
        setGamePage(button.dataset.page);
    });
});

const originalRenderInventory = renderInventory;

renderInventory = function () {
    originalRenderInventory();

    if (!inventory) {
        return;
    }

    renderPlayerProfile();

    if (activeGamePage === "customization") {
        renderWardrobe();
    }
};

function renderPlayerProfile() {
    const profile = inventory.profile || {};
    const number = value => Number(value || 0).toLocaleString("ru-RU");
    document.getElementById("credits-value").textContent = number(profile.credits);
    document.getElementById("gold-value").textContent = number(profile.gold);
    document.getElementById("player-faction").textContent = profile.faction || "—";
    document.getElementById("player-level").textContent = number(profile.level || 1);
    document.getElementById("player-reputation").textContent = profile.reputation || "—";
    document.getElementById("experience-value").textContent =
        `${number(profile.experience)} / ${number(profile.experienceToNextLevel)}`;
    const progress = profile.experienceToNextLevel > 0
        ? Math.min(100, profile.experience / profile.experienceToNextLevel * 100)
        : 0;
    document.getElementById("experience-progress").style.width = `${progress}%`;
    for (const [id, source] of [
        ["player-portrait", profile.portrait],
        ["faction-emblem", profile.factionEmblem]
    ]) {
        const element = document.getElementById(id);
        element.replaceChildren();
        element.classList.toggle("has-image", Boolean(source));
        if (id === "faction-emblem") {
            element.hidden = !source;
        }
        if (source) {
            element.appendChild(createImage(source, ""));
        }
    }
}

function formatStat(value, digits = 0) {
    const number = Number(value);

    return value !== null &&
    value !== undefined &&
    Number.isFinite(number)
        ? number.toFixed(digits)
        : "—";
}

function createStatsGroup(title) {
    const group = createElement(
        "div",
        "stats-group"
    );

    group.appendChild(
        createElement(
            "div",
            "stats-group-title",
            title
        )
    );

    return group;
}

function addStatBar(
    group,
    title,
    value,
    maximum,
    color,
    suffix = "",
    digits = 0
) {
    const row = createElement(
        "div",
        "stat-row"
    );

    const track = createElement(
        "div",
        "stat-track"
    );

    const progress = createElement(
        "div",
        "stat-progress"
    );

    const ratio =
        maximum > 0
            ? Math.min(1, Math.max(0, value / maximum))
            : 0;

    progress.style.width =
        `${ratio * 100}%`;

    progress.style.setProperty(
        "--stat-color",
        color
    );

    track.appendChild(progress);

    row.append(
        createElement(
            "span",
            "stat-name",
            title
        ),
        track,
        createElement(
            "span",
            "stat-value",
            `${formatStat(value, digits)} / ${formatStat(maximum, digits)}${suffix}`
        )
    );

    group.appendChild(row);
}

function addStatValue(group, title, value) {
    const row = createElement(
        "div",
        "stat-row"
    );

    row.append(
        createElement(
            "span",
            "stat-name",
            title
        ),
        createElement(
            "span",
            "stat-number",
            value
        )
    );

    group.appendChild(row);
}

window.updateInventoryStats = function (stats) {
    const container =
        document.getElementById("player-statistics");

    container.replaceChildren();

    if (!stats) {
        return;
    }

    const organism =
        createStatsGroup("Состояние организма");

    addStatBar(
        organism,
        "Здоровье",
        stats.hitPoints,
        stats.maxHitPoints,
        "#718c4d"
    );

    addStatBar(
        organism,
        "Выносливость",
        stats.stamina,
        stats.maxStamina,
        "#718c4d"
    );

    addStatBar(
        organism,
        "Сытость",
        stats.satiety * 100,
        100,
        "#aa8246"
    );

    addStatBar(
        organism,
        "Гидратация",
        stats.hydration * 100,
        100,
        "#4d91a4"
    );

    const physical =
        createStatsGroup("Физические характеристики");

    addStatBar(
        physical,
        "Переносимый вес",
        stats.carryWeight,
        stats.maxWeight,
        "#a68a4b",
        " кг",
        1
    );

    addStatValue(
        physical,
        "Регенерация HP",
        formatStat(stats.hitPointsRegeneration, 2)
    );

    addStatValue(
        physical,
        "Регенерация SP",
        formatStat(stats.staminaRegeneration, 2)
    );

    const conditions =
        createStatsGroup("Негативные состояния");

    addStatValue(
        conditions,
        "Кровотечение",
        formatStat(stats.bleedingStacks)
    );

    addStatValue(
        conditions,
        "Облучение",
        formatStat(stats.radiationStacks)
    );

    addStatValue(
        conditions,
        "Интоксикация",
        formatStat(stats.intoxicationStacks)
    );

    const status =
        createStatsGroup("Состояние персонажа");

    addStatValue(
        status,
        "Голод",
        stats.isHungry ? "Да" : "Нет"
    );

    addStatValue(
        status,
        "Жажда",
        stats.isThirsty ? "Да" : "Нет"
    );

    addStatValue(
        status,
        "Перегрузка",
        stats.isOverloaded ? "Да" : "Нет"
    );

    addStatValue(
        status,
        "Критическое здоровье",
        stats.isCriticalHealth ? "Да" : "Нет"
    );

    addStatValue(
        status,
        "Возможность спринта",
        stats.canSprint ? "Да" : "Нет"
    );

    addStatValue(
        status,
        "Состояние",
        stats.isAlive ? "Жив" : "Мёртв"
    );

    container.append(
        organism,
        physical,
        conditions,
        status
    );

    const settings = inventory?.statsSettings;
    if (settings) {
        const parameters = createStatsGroup("Параметры организма");
        const fields = [
            ["Расход на спринт", "sprintStaminaUsage", "/с"],
            ["Расход на прыжок", "jumpStaminaUsage", ""],
            ["Минимум для спринта", "minimumSprintStamina", ""],
            ["Расход сытости", "satietyDrainPerSecond", "/с"],
            ["Расход гидратации", "hydrationDrainPerSecond", "/с"],
            ["Порог голода", "hungryThreshold", ""],
            ["Порог жажды", "thirstThreshold", ""],
            ["Штраф регенерации от голода", "hungryRegenerationPenalty", ""],
            ["Штраф регенерации от жажды", "thirstRegenerationPenalty", ""],
            ["Порог критического здоровья", "criticalHealthThreshold", ""]
        ];
        for (const [label, key, suffix] of fields) {
            addStatValue(parameters, label,
                Number(settings[key]).toLocaleString("ru-RU", {
                    maximumFractionDigits: 5
                }) + suffix);
        }
        container.appendChild(parameters);
    }
};

const originalUpdateInventoryUsage =
    window.updateInventoryUsage;

window.updateInventoryUsage = function (state) {
    originalUpdateInventoryUsage?.(state);

    if (!state?.open &&
        activeGamePage !== "inventory") {
        setGamePage("inventory");
    }
};
