"use strict";

const mainEquipmentLayout = [
    {
        id: 105,
        name: "Шлем",
        icon: "helmet",
        x: 10,
        y: 38,
        width: 124,
        height: 146,
        modules: [
            {
                id: 107,
                name: "Маска",
                icon: "mask",
                area: "2 / 3"
            },
            {
                id: 201,
                name: "ПНВ / Налобный фонарь",
                short: "ПНВ",
                area: "3 / 3"
            },
            {
                id: 202,
                name: "Забрало",
                short: "ЗБ",
                area: "4 / 3"
            }
        ]
    },
    {
        id: 126,
        name: "Бронежилет",
        icon: "armor",
        x: 302,
        y: 38,
        width: 124,
        height: 146,
        modules: [
            {
                id: 203,
                name: "Бронепластина",
                short: "БП",
                area: "2 / 3"
            },
            {
                id: 133,
                name: "Пояс",
                icon: "vest",
                area: "3 / 3"
            },
            {
                id: 204,
                name: "Артефакт 1",
                short: "А1",
                area: "4 / 1"
            },
            {
                id: 205,
                name: "Артефакт 2",
                short: "А2",
                area: "4 / 2"
            },
            {
                id: 206,
                name: "Артефакт 3",
                short: "А3",
                area: "4 / 3"
            }
        ]
    },
    {
        id: 121,
        name: "Перчатки",
        icon: "hands",
        x: 25,
        y: 194,
        width: 94,
        height: 86
    },
    {
        id: 127,
        name: "Рюкзак",
        icon: "backpack",
        x: 317,
        y: 194,
        width: 94,
        height: 86
    },
    {
        id: 52,
        name: "Пистолет [3]",
        icon: "secondary",
        x: 25,
        y: 290,
        width: 94,
        height: 86
    },
    {
        id: null,
        name: "Нож [B]",
        icon: "melee",
        x: 317,
        y: 290,
        width: 94,
        height: 86
    }
];

const lowerEquipmentLayout = [
    {
        id: 50,
        name: "Основное оружие [1]",
        icon: "primary"
    },
    {
        id: 51,
        name: "Вторичное оружие [2]",
        icon: "primary"
    }
];

const weaponModuleLayout = [
    {
        kind: 1,
        name: "Прицел",
        short: "ОП"
    },
    {
        kind: 2,
        name: "Дульное устройство",
        short: "ДУ"
    },
    {
        kind: 3,
        hideWhenUnavailable: true,
        name: "Магазин",
        short: "МГ"
    },
    {
        kind: 4,
        name: "Подствольный модуль",
        short: "ПМ"
    },
    {
        kind: 5,
        name: "Тактический модуль",
        short: "ТМ"
    },
    {
        kind: 6,
        name: "Крепление",
        short: "КР"
    }
];

let activeGamePage = "inventory";

function getPrimaryEquipmentSlots() {
    const result = new Map();

    const priorities = [
        126, 127, 105, 121,
        50, 51, 52,
        133, 107,
        201, 202, 203,
        204, 205, 206
    ];

    priorities.forEach(slotId => {
        const item = inventory.combatEquipment?.[slotId];

        if (item && !result.has(item.instanceId)) {
            result.set(item.instanceId, slotId);
        }
    });

    return result;
}

function createGearSlot(definition, primarySlots, isModule = false) {
    const slot = createElement(
        "div",
        isModule
            ? "slot module-slot"
            : "slot equipment-slot"
    );

    slot.setAttribute("aria-label", definition.name);

    const item = definition.id !== null
        ? inventory.combatEquipment?.[definition.id]
        : null;

    const duplicate = item &&
        primarySlots.get(item.instanceId) !== definition.id;

    const integrated =
        definition.id === 202 &&
        inventory.helmetHasIntegratedVisor;

    const available =
        inventory.moduleAvailability?.[definition.id] !== false;

    const locked =
        definition.id === null ||
        duplicate ||
        integrated ||
        !available;

    if (locked) {
        slot.classList.add("gear-locked");
        slot.setAttribute("aria-disabled", "true");

        if (integrated) {
            slot.classList.add("integrated-module");

            slot.appendChild(
                createElement(
                    "span",
                    "module-label",
                    "Встроено"
                )
            );

            slot.title = "Встроенное забрало шлема";
        } else if (duplicate) {
            renderEmptySlot(slot, {
                name: definition.name,
                icon: "locked"
            });

            slot.title = "Занято другим предметом";
        } else {
            renderEmptySlot(slot, definition);

            if (!textures[definition.icon] && definition.short) {
                slot.appendChild(
                    createElement(
                        "span",
                        "module-label",
                        definition.short
                    )
                );
            }

            slot.title = definition.name +
                " · Модуль недоступен";
        }
    } else {
        slot.dataset.container = "equipment";
        slot.dataset.slotId = definition.id;

        if (item) {
            renderItem(slot, item);
        } else {
            renderEmptySlot(slot, definition);

            if (!textures[definition.icon] && definition.short) {
                slot.appendChild(
                    createElement(
                        "span",
                        "module-label",
                        definition.short
                    )
                );
            }
        }
    }

    const binding =
        definition.name.match(/ \[([123B])\]$/);

    if (binding) {
        slot.appendChild(
            createElement(
                "span",
                "equipment-slot-key",
                binding[1]
            )
        );
    }

    return slot;
}

function createEquipmentBlock(definition, primarySlots) {
    const block = createElement(
        "div",
        "gear-block"
    );

    if (definition.x !== undefined) {
        block.style.left = `${definition.x}px`;
        block.style.top = `${definition.y}px`;
        block.style.width = `${definition.width}px`;
        block.style.height = `${definition.height}px`;
    }

    const hasModules = Boolean(definition.modules?.length);

    block.classList.add(
        hasModules
            ? "gear-module-group"
            : "gear-single-group"
    );

    const caption = createElement(
        "div",
        "gear-group-title",
        definition.name.replace(/ \[[123B]\]$/, "")
    );

    block.appendChild(caption);

    const mainSlot = createGearSlot(
        definition,
        primarySlots
    );

    mainSlot.classList.add("gear-main-slot");

    block.appendChild(mainSlot);

    if (hasModules) {
        definition.modules.forEach(module => {
            const slot = createGearSlot(
                module,
                primarySlots,
                true
            );

            slot.style.gridArea = module.area;

            block.appendChild(slot);
        });
    }

    return block;
}

function createWeaponModuleSlot(
    weaponSlot,
    definition,
    state
) {
    const slot = createElement(
        "div",
        "slot module-slot weapon-module-slot"
    );

    const module = state?.slots.find(
        value => value.kind === definition.kind
    );

    const item = module?.item;

    const available =
        Boolean(state) &&
        (
            Boolean(item) ||
            (module?.compatibleTypeIds?.length || 0) > 0
        );

    slot.title = definition.name;

    if (!available) {
        slot.classList.add("gear-locked");
        slot.setAttribute("aria-disabled", "true");

        slot.title += " · Недоступно";
    } else {
        slot.dataset.container = "weapon-module";
        slot.dataset.slotIndex = definition.kind;
        slot.dataset.weaponSlot = weaponSlot;
        slot.dataset.weaponId = state.weaponId;
    }

    if (item) {
        renderItem(slot, item);
    } else {
        slot.appendChild(
            createElement(
                "span",
                "module-label",
                definition.short
            )
        );
    }

    return slot;
}

function createWeaponEquipmentBlock(
    definition,
    primarySlots
) {
    const block = createElement(
        "div",
        "gear-block weapon-module-group"
    );

    const title = createElement(
        "div",
        "gear-group-title",
        definition.name.replace(/ \[[12]\]$/, "")
    );

    block.appendChild(title);

    const mainSlot = createGearSlot(
        definition,
        primarySlots
    );

    mainSlot.classList.add("gear-main-slot");

    block.appendChild(mainSlot);

    const modules = createElement(
        "div",
        "weapon-modules"
    );

    const state =
        inventory.weaponModules?.[definition.id];

    weaponModuleLayout.forEach(module => {
        if (state && module.hideWhenUnavailable) {
            const magazine = state.slots.find(slot => slot.kind === module.kind);
            if (!magazine?.item && !magazine?.compatibleTypeIds?.length) {
                return;
            }
        }

        modules.appendChild(
            createWeaponModuleSlot(
                definition.id,
                module,
                state
            )
        );
    });

    block.appendChild(modules);

    return block;
}

renderEquipment = function () {
    elements.equipment.replaceChildren();

    const primarySlots = getPrimaryEquipmentSlots();

    mainEquipmentLayout.forEach(definition => {
        elements.equipment.appendChild(
            createEquipmentBlock(
                definition,
                primarySlots
            )
        );
    });

    const row = createElement(
        "div",
        "equipment-row"
    );

    lowerEquipmentLayout.forEach(definition => {
        row.appendChild(
            createWeaponEquipmentBlock(
                definition,
                primarySlots
            )
        );
    });

    elements.equipment.appendChild(row);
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

    const groupNames = {
        Jacket: "Куртка",
        Pants: "Штаны",
        Shoes: "Обувь",
        Head: "Голова / головной убор",
        Hat: "Головной убор",
        Hands: "Руки",
        Hair: "Волосы",
        Moustache: "Усы",
        Beard: "Борода",
        Eyes: "Глаза",
        Mouth: "Рот",
        Ears: "Уши"
    };
    const groups = [...new Set(
        (inventory.appearanceOptions || []).map(item => item.group)
    )].map(id => ({ id, title: groupNames[id] || id }));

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
            variants.length === 0 || (variants.length === 1 && selectedIndex >= 0);

        next.disabled =
            variants.length === 0 || (variants.length === 1 && selectedIndex >= 0);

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
        if (selected?.canToggleHood) {
            const hood = createElement("button", "hood-button",
                selected.hoodRaised ? "Снять капюшон" : "Надеть капюшон");
            hood.addEventListener("click", () => window.toggleHood(selected.modelTypeId));
            card.appendChild(hood);
        }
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
            : "Инвентарь [I]";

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
    window.observeInventoryIcons?.();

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
    const wasOpen = document.body.classList.contains("inventory-window-open");
    originalUpdateInventoryUsage?.(state);
    if (wasOpen !== Boolean(state?.open)) window.observeInventoryIcons?.();

    if (!state?.open &&
        activeGamePage !== "inventory") {
        setGamePage("inventory");
    }
};
