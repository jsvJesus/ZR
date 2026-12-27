"use strict";

const equipmentGroups = [
    {name: "head", slots: [
        {id: 107, name: "Mask", icon: "mask"},
        {id: 105, name: "Head", icon: "helmet"},
        {id: 106, name: "Face", icon: "glasses"}
    ]},
    {name: "left", slots: [
        {id: 126, name: "Armor", icon: "armor"},
        {id: 127, name: "Backpack", icon: "backpack"}
    ]},
    {name: "right", slots: [
        {id: 121, name: "Gloves", icon: "hands"},
        {id: 133, name: "Belt", icon: "belt"}
    ]},
    {name: "weapons", slots: [
        {id: 50, name: "Primary Weapon", icon: "primary", key: "1"},
        {id: 52, name: "Pistol", icon: "secondary", key: "3"},
        {id: 51, name: "Secondary Weapon", icon: "primary", key: "2"},
        {id: null, name: "Knife", icon: "melee", key: "B"}
    ]}
];

let latestStats = null;

function getPrimaryEquipmentSlots() {
    const result = new Map();
    const priorities = [126, 127, 105, 121, 50, 51, 52, 107, 106, 133];
    for (const id of priorities) {
        const item = inventory.combatEquipment?.[id];
        if (item && !result.has(item.instanceId)) result.set(item.instanceId, id);
    }
    return result;
}

function createGearSlot(definition, primarySlots) {
    const {id, name, key} = definition;
    const slot = createElement("div", "slot equipment-slot");
    slot.setAttribute("aria-label", name);

    const item = inventory.combatEquipment?.[id];
    const duplicate = item && primarySlots.get(item.instanceId) !== id;
    if (id === null || duplicate) {
        slot.classList.add("gear-locked");
        slot.setAttribute("aria-disabled", "true");
        renderEmptySlot(slot, duplicate ? {name, icon: "locked"} : definition);
        if (duplicate) slot.title = "Занято другим предметом";
    } else {
        slot.dataset.container = "equipment";
        slot.dataset.slotId = id;
        if (item) {
            renderItem(slot, item);
            slot.appendChild(createElement("span", "gear-caption", item.name));
        } else {
            renderEmptySlot(slot, definition);
        }
    }

    if (key) slot.appendChild(createElement("span", "equipment-slot-key", key));
    return slot;
}

function renderEquipment() {
    const primarySlots = getPrimaryEquipmentSlots();
    const groups = equipmentGroups.map(group => {
        const row = createElement("div", "gear-" + group.name);
        for (const definition of group.slots) {
            row.appendChild(createGearSlot(definition, primarySlots));
        }
        return row;
    });
    elements.equipment.replaceChildren(...groups);
}

function setCharacterTab(tab) {
    activeCharacterTab = tab;
    document.getElementById("equipment-layout").hidden = tab !== "equipment";
    document.getElementById("profile-window").hidden = tab !== "characteristics";
    document.getElementById("achievements").hidden = tab !== "achievements";
    document.querySelectorAll("[data-character-tab]").forEach(button => {
        const selected = button.dataset.characterTab === tab;
        if (selected) {
            document.getElementById("character-title").textContent = button.dataset.title;
        }
        button.classList.toggle("active", selected);
        button.setAttribute("aria-pressed", String(selected));
    });
    if (tab === "characteristics") window.updateInventoryStats(latestStats);
}

document.querySelectorAll("[data-character-tab]").forEach(button => {
    button.addEventListener("click", () => postWidgetEvent(elements.gearWindow, button.dataset.characterTab));
});

function renderPlayerProfile() {
    const profile = inventory.profile || {};
    const number = value => Number(value || 0).toLocaleString("ru-RU");
    for (const key of ["credits", "gold"]) {
        const value = profile[key] == null ? "—" : number(profile[key]);
        document.getElementById(key + "-value").textContent = value;
    }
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
    latestStats = stats;
    if (document.getElementById("profile-window").hidden) return;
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
