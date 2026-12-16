"use strict";

const quickSlotKeys = ["5", "6", "7", "8", "9", "0"];

const elements = {
    root: document.documentElement,
    grid: document.getElementById("inventory-grid"),
    equipment: document.getElementById("equipment-slots"),
    quickSlots: document.getElementById("quick-slots"),
    playerName: document.getElementById("player-name"),
    weight: document.getElementById("weight-value"),
    capacity: document.getElementById("capacity-value"),
    tooltip: document.getElementById("item-tooltip"),
    tooltipName: document.getElementById("tooltip-name"),
    tooltipDescription: document.getElementById("tooltip-description"),
    tooltipProperties: document.getElementById("tooltip-properties")
};

const equipmentSlots = [
    { id: 105, x: 158, y: 66, name: "Шлем", icon: "helmet" },
    { id: 106, x: 227, y: 66, name: "Очки" },
    { id: 107, x: 296, y: 66, name: "Маска", icon: "mask" },
    { id: 108, x: 365, y: 66, name: "Наушники" },

    { id: 109, x: 21, y: 152, name: "Нижнее бельё" },
    { id: 110, x: 89, y: 152, name: "Майка", icon: "shirt" },
    { id: 111, x: 21, y: 220, name: "Нижние штаны", icon: "pants" },
    { id: 112, x: 89, y: 220, name: "Рубашка", icon: "shirt" },
    { id: 113, x: 21, y: 288, name: "Носки" },
    { id: 114, x: 89, y: 288, name: "Средний слой", icon: "shirt" },

    { id: 115, x: 434, y: 152, name: "Головной убор", icon: "helmet" },
    { id: 116, x: 502, y: 152, name: "Декор головы", icon: "helmet" },
    { id: 117, x: 434, y: 220, name: "Куртка", icon: "shirt" },
    { id: 118, x: 502, y: 220, name: "Декор тела", icon: "shirt" },
    { id: 119, x: 434, y: 288, name: "Штаны", icon: "pants" },
    { id: 120, x: 502, y: 288, name: "Декор ног", icon: "pants" },
    { id: 121, x: 434, y: 356, name: "Перчатки", icon: "hands" },
    { id: 122, x: 502, y: 356, name: "Декор рук", icon: "hands" },
    { id: 123, x: 434, y: 424, name: "Обувь", icon: "boots" },
    { id: 124, x: 502, y: 424, name: "Декор обуви", icon: "boots" },

    { id: 125, x: 21, y: 356, name: "Разгрузка" },
    { id: 126, x: 89, y: 356, name: "Броня", icon: "armor" },
    { id: 127, x: 21, y: 424, name: "Рюкзак", icon: "backpack" },
    { id: 133, x: 89, y: 424, name: "Пояс" },

    { id: 50, x: 190, y: 444, name: "Основное оружие", icon: "primary" },
    { id: 51, x: 258, y: 444, name: "Второе основное оружие", icon: "primary" },
    { id: 52, x: 326, y: 444, name: "Дополнительное оружие", icon: "secondary" }
];

let textures = {};
let inventory = null;
let activeFilter = "All";
let activeSubcategory = "";
let activeCharacterTab = "equipment";

const additionalClothingSlots = [
    { id: 101, x: 89, y: 66, name: "Голова" },
    { id: 102, x: 16, y: 510, name: "Тело" },
    { id: 103, x: 85, y: 510, name: "Ноги" },
    { id: 104, x: 154, y: 510, name: "Руки" },
    { id: 128, x: 223, y: 510, name: "Ступни" },
    { id: 129, x: 292, y: 510, name: "Предплечья" },
    { id: 130, x: 361, y: 510, name: "Волосы" },
    { id: 131, x: 430, y: 510, name: "Усы" },
    { id: 132, x: 499, y: 510, name: "Борода" }
];

const defaultCombatSlots = new Set([
    50, 51, 52,
    105, 106, 107, 108,
    121, 125, 126, 127
]);

function getCharacterSlotDefinitions() {
    const definitions = [
        ...equipmentSlots,
        ...additionalClothingSlots
    ];

    if (activeCharacterTab === "customization") {
        return definitions
            .filter(definition =>
                definition.id >= 101 &&
                definition.id <= 133
            )
            .map(definition => ({
                ...definition,
                id: definition.id + 1000
            }));
    }

    const availableSlots = new Set(
        defaultCombatSlots
    );

    Object.keys(
        inventory.combatEquipment || {}
    ).forEach(id => {
        availableSlots.add(Number(id));
    });

    inventory.backpack.forEach(item => {
        if (item.wearableCategory !== "Equipment") {
            return;
        }

        item.allowedSlots.forEach(id => {
            availableSlots.add(id);
        });
    });

    return definitions.filter(definition =>
        availableSlots.has(definition.id)
    );
}

function createElement(tag, className, text) {
    const node = document.createElement(tag);

    if (className) {
        node.className = className;
    }

    if (text !== undefined) {
        node.textContent = text;
    }

    return node;
}

function createImage(source, className) {
    const image = createElement("img", className);

    image.src = source;
    image.alt = "";
    image.draggable = false;

    return image;
}

window.setInventoryTextures = function (data) {
    textures = data || {};

    Object.entries(textures).forEach(([name, source]) => {
        if (!source) {
            elements.root.style.removeProperty(`--${name}`);
            return;
        }

        elements.root.style.setProperty(
            `--${name}`,
            `url("${source}")`
        );
    });

    document.querySelectorAll("[data-close]").forEach(button => {
        button.classList.toggle(
            "has-texture",
            Boolean(textures.close)
        );
    });

    if (inventory) {
        renderInventory();
    }
};

window.updateInventory = function (snapshot) {
    inventory = snapshot;

    renderSubcategories();
    renderInventory();
};

function renderInventory() {
    if (!inventory) {
        return;
    }

    elements.playerName.textContent =
        inventory.playerName || "";

    renderBackpack();
    renderEquipment();
    renderQuickSlots();
    renderWeight();
}

function matchesClassFilter(item) {
    if (activeFilter === "All") {
        return true;
    }

    if (activeFilter === "Other") {
        return [
            "Gadget",
            "Part",
            "Loot",
            "Explosion"
        ].includes(item.itemClass);
    }

    return item.itemClass === activeFilter;
}

function matchesFilter(item) {
    return matchesClassFilter(item) &&
        (activeSubcategory === "" || String(item.categoryId) === activeSubcategory);
}

function renderSubcategories() {
    const selector = document.getElementById("inventory-subcategory");
    const names = new Map();
    (inventory?.backpack || []).filter(matchesClassFilter).forEach(item => {
        if (item.categoryId != null) {
            names.set(String(item.categoryId), item.categoryName || `Категория ${item.categoryId}`);
        }
    });
    if (!names.has(activeSubcategory)) activeSubcategory = "";
    selector.replaceChildren(new Option("Все подкатегории", ""));
    [...names].sort((a, b) => a[1].localeCompare(b[1], "ru")).forEach(([id, name]) => {
        selector.add(new Option(name, id));
    });
    selector.value = activeSubcategory;
}

document.getElementById("inventory-subcategory").addEventListener("change", event => {
    activeSubcategory = event.target.value;
    hideTooltip();
    if (inventory) renderBackpack();
});

function renderBackpack() {
    const scroll = document.getElementById(
        "inventory-scroll"
    );

    const scrollTop = scroll.scrollTop;

    elements.grid.replaceChildren();

    const grid = elements.grid;
    grid.style.gridTemplateColumns = `repeat(${inventory.columns}, var(--cell-size))`;
    for (let index = 0; index < inventory.maxSlots; index++) {
        const cell = createElement("div", "slot grid-cell");
        cell.dataset.container = "backpack";
        cell.dataset.slotIndex = index;
        cell.style.gridColumn = index % inventory.columns + 1;
        cell.style.gridRow = Math.floor(index / inventory.columns) + 1;
        cell.classList.toggle("backpack-extension", index >= inventory.baseSlots);
        grid.appendChild(cell);
    }

    let count = 0;
    for (const item of inventory.backpack) {
        const slot = createElement("div", "slot grid-item");
        slot.dataset.container = "backpack";
        slot.setAttribute("aria-label", item.name);
        renderItem(slot, item);
        placeGridItem(slot, item);
        if (matchesFilter(item)) count++;
        else slot.classList.add("filtered-out");
        grid.appendChild(slot);
    }
    document.getElementById("inventory-count").textContent =
        count === inventory.backpack.length ? `Предметов ${count}` :
            `Показано ${count} из ${inventory.backpack.length}`;
    document.getElementById("auto-sort").checked = inventory.autoSort;
    const silver = inventory.profile?.silver;
    document.getElementById("silver").textContent = silver == null ? "—" :
        Number(silver).toLocaleString("ru-RU");

    scroll.scrollTop = scrollTop;
}

function renderEquipment() {
    elements.equipment.replaceChildren();

    const slots = getCharacterSlotDefinitions();

    const equipped =
        activeCharacterTab === "customization"
            ? inventory.customization
            : inventory.combatEquipment;

    slots.forEach(definition => {
        const slot = createElement(
            "div",
            "slot equipment-slot"
        );

        slot.style.left = `${definition.x}px`;
        slot.style.top = `${definition.y}px`;

        slot.dataset.container = "equipment";
        slot.dataset.slotId = definition.id;

        const item = equipped?.[definition.id];

        if (item) {
            renderItem(slot, item);
        } else {
            renderEmptySlot(slot, definition);
        }

        elements.equipment.appendChild(slot);
    });
}

function renderGadgetSlots() {
    for (let index = 0; index < 8; index++) {
        const slot = createElement(
            "div",
            "slot equipment-slot"
        );

        slot.style.left = `${16 + index * 69}px`;
        slot.style.top = "510px";

        slot.dataset.container = "gadget";
        slot.dataset.slotIndex = index;

        if (textures.locked) {
            slot.appendChild(
                createImage(
                    textures.locked,
                    "empty-icon"
                )
            );
        } else {
            slot.appendChild(
                createElement(
                    "span",
                    "slot-label",
                    "Закрыто"
                )
            );
        }

        elements.equipment.appendChild(slot);
    }
}

function renderEmptySlot(slot, definition) {
    const source = textures[definition.icon];
    slot.title = definition.name;
    slot.setAttribute("aria-label", definition.name);

    if (source) {
        slot.appendChild(
            createImage(source, "empty-icon")
        );
    }
}

function renderQuickSlots() {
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
                quickSlotKeys[index]
            )
        );

        if (item) {
            renderItem(slot, item);
        }

        elements.quickSlots.appendChild(slot);
    });
}

function renderItem(slot, item) {
    slot.dataset.instanceId = item.instanceId;
    slot.dataset.typeId = item.typeId;

    const isWeapon =
        item.itemClass === "Weapon";

    const isMagazine =
        item.itemClass === "Part" &&
        item.magazine != null;

    if (item.icon) {
        slot.appendChild(
            createImage(
                item.icon,
                "item-icon"
            )
        );
    } else {
        slot.appendChild(
            createElement(
                "span",
                "missing-icon",
                item.name
            )
        );
    }

    if (isWeapon && item.magazine != null) {
        const magazine = item.magazine;

        const counter = createElement(
            "span",
            "item-magazine-counter",
            `${magazine.count}/${magazine.capacity}`
        );

        if (magazine.count === 0) {
            counter.classList.add(
                "magazine-empty"
            );
        } else if (
            magazine.capacity > 0 &&
            magazine.count >= magazine.capacity
        ) {
            counter.classList.add(
                "magazine-full"
            );
        }

        slot.appendChild(counter);
    } else if (!isMagazine && item.quantity > 1) {
        slot.appendChild(
            createElement(
                "span",
                "item-quantity",
                item.quantity
            )
        );
    } else if (
        !isMagazine &&
        item.usesRemaining != null
    ) {
        slot.appendChild(
            createElement(
                "span",
                "item-quantity",
                item.initialUses > 1 ? `${item.usesRemaining}/${item.initialUses}` : item.usesRemaining
            )
        );
    }

    if (isMagazine) {
        renderMagazineCapacity(
            slot,
            item.magazine
        );

        if (
            item.condition != null &&
            item.condition <= 0 &&
            textures.broken
        ) {
            slot.appendChild(
                createImage(
                    textures.broken,
                    "broken-icon"
                )
            );
        }
    } else if (item.condition != null) {
        renderCondition(
            slot,
            item.condition
        );
    }

    slot.addEventListener(
        "mouseenter",
        event => showTooltip(item, event)
    );

    slot.addEventListener(
        "mousemove",
        event => moveTooltip(event)
    );

    slot.addEventListener(
        "mouseleave",
        hideTooltip
    );
}

function renderMagazineCapacity(slot, magazine) {
    const capacity = Math.max(
        0,
        Number(magazine.capacity) || 0
    );

    const count = Math.max(
        0,
        Number(magazine.count) || 0
    );

    const fill = capacity > 0
        ? Math.max(
            0,
            Math.min(
                100,
                count / capacity * 100
            )
        )
        : 0;

    const track = createElement(
        "div",
        "condition-track magazine-capacity-track"
    );

    const bar = createElement(
        "div",
        "condition-value magazine-capacity-value"
    );

    bar.style.width = `${fill}%`;

    track.appendChild(bar);
    slot.appendChild(track);
}

function renderCondition(slot, condition) {
    const value = Math.max(
        0,
        Math.min(100, condition)
    );

    const track = createElement(
        "div",
        "condition-track"
    );

    const bar = createElement(
        "div",
        "condition-value"
    );

    bar.style.width = `${value}%`;

    bar.style.backgroundColor =
        condition >= 70
            ? "#799957"
            : condition >= 30
                ? "#b5a15b"
                : "#b95245";

    track.appendChild(bar);

    slot.appendChild(track);

    if (condition <= 0 && textures.broken) {
        slot.appendChild(
            createImage(
                textures.broken,
                "broken-icon"
            )
        );
    }
}

function renderWeight() {
    const weight = Number(inventory.weight);
    const maximum = Number(inventory.maxWeight);

    const unknown =
        inventory.unknownWeightCount > 0
            ? " + ?"
            : "";

    elements.weight.textContent =
        `${weight.toFixed(2)}${unknown} / ` +
        `${maximum.toFixed(2)} кг`;

    elements.weight.classList.toggle(
        "overloaded",
        weight > maximum
    );

    elements.capacity.textContent =
        `${inventory.usedSlots} / ${inventory.maxSlots}`;

    const bonus = document.getElementById("backpack-bonus");
    bonus.hidden = !inventory.backpackSlotBonus && !inventory.backpackWeightBonus;
    if (!bonus.hidden) {
        const kg = Number(inventory.backpackWeightBonus).toLocaleString("ru-RU");
        bonus.textContent = `Рюкзак  +${kg} кг · +${inventory.backpackSlotBonus} яч.`;
    }
}

const weaponModuleNames = {
    Sight: "Прицел",
    Muzzle: "Дульное устройство",
    Magazine: "Магазин",
    Underbarrel: "Подствольный модуль",
    Tactical: "Тактический модуль",
    Mount: "Крепление"
};

function formatModuleModifier(value) {
    const number = Number(value);

    if (!Number.isFinite(number)) {
        return "—";
    }

    const delta = (number - 1) * 100;

    if (Math.abs(delta) < 0.0001) {
        return "Без изменений";
    }

    const sign = delta > 0
        ? "+"
        : "";

    return `${sign}${delta.toFixed(1)}%`;
}

function itemProperties(item) {
    const properties = [];
    if (item.grid) {
        const {width, height} = gridShape(item);
        properties.push(`Размер: ${width} × ${height}${item.grid.canRotate ? " · поворот R" : ""}`);
    }
    if (item.categoryName) {
        properties.push(`Категория: ${item.categoryName}`);
    }

    const module = item.moduleInfo;
    const magazine = item.magazine;
    const stats = item.weaponStats;

    if (item.quantity > 1) {
        properties.push(
            `Количество: ${item.quantity}`
        );
    }

    const totalWeight = item.totalWeight ??
        stats?.totalWeight ??
        (
            item.unitWeight != null
                ? item.unitWeight * item.quantity
                : null
        );

    if (totalWeight != null) {
        properties.push(
            `Вес: ${Number(totalWeight).toFixed(2)} кг`
        );
    }

    if (item.condition != null) {
        properties.push(
            `Состояние: ${Number(item.condition).toFixed(1)}%`
        );
    }

    if (item.flaskCapacity) {
        properties.push(`Вода: ${item.usesRemaining} / ${item.flaskCapacity} глотков`);
        properties.push("Воду из водоёма можно набрать у берега. Она не очищена.");
    }

    if (item.canUse && item.useTime != null) {
        properties.push(
            `Время применения: ${Number(item.useTime).toFixed(1)} сек.`
        );
    }

    if (item.usesRemaining != null && !item.flaskCapacity) {
        properties.push(
            `Использований: ${item.usesRemaining}`
        );
    }

    if (module) {
        properties.push("");
        properties.push("ХАРАКТЕРИСТИКИ МОДУЛЯ");

        properties.push(
            `Тип: ${weaponModuleNames[module.kind] || "Компонент оружия"}`
        );

        properties.push(
            `Съёмный: ${module.canDetach ? "Да" : "Нет"}`
        );

        if (module.recoilMultiplier != null) {
            properties.push(
                `Отдача: ${formatModuleModifier(module.recoilMultiplier)}`
            );
        }

        if (module.spreadMultiplier != null) {
            properties.push(
                `Разброс: ${formatModuleModifier(module.spreadMultiplier)}`
            );
        }

        if (module.scopeType) {
            properties.push(
                "Оптическая система: Есть"
            );

            properties.push(
                `Штатный прицел: ${
                    module.disableStandardSight
                        ? "Отключается"
                        : "Не отключается"
                }`
            );
        }

        if (
            module.ammoCapacity != null &&
            magazine == null
        ) {
            properties.push(
                `Вместимость: ${module.ammoCapacity} патр.`
            );
        }
    }

    if (magazine != null) {
        const capacity = Math.max(
            0,
            Number(magazine.capacity) || 0
        );

        const count = Math.max(
            0,
            Number(magazine.count) || 0
        );

        const fill = capacity > 0
            ? Math.min(
                100,
                count / capacity * 100
            )
            : 0;

        properties.push("");
        properties.push("МАГАЗИН");

        properties.push(
            `Патроны: ${count} / ${capacity}`
        );

        properties.push(
            `Вместимость: ${capacity} патр.`
        );

        properties.push(
            `Заполненность: ${fill.toFixed(0)}%`
        );

        properties.push(
            `Свободно: ${Math.max(0, capacity - count)} патр.`
        );

        if (magazine.ammoName) {
            properties.push(
                `Боеприпасы: ${magazine.ammoName}`
            );
        }

        const ammoWeight =
            item.totalWeight != null &&
            item.unitWeight != null &&
            item.itemClass === "Part"
                ? Math.max(
                    0,
                    item.totalWeight - item.unitWeight
                )
                : null;

        if (ammoWeight != null) {
            properties.push(
                `Вес патронов: ${ammoWeight.toFixed(2)} кг`
            );
        }
    }

    if (stats) {
        properties.push("");
        properties.push("ХАРАКТЕРИСТИКИ ОРУЖИЯ");

        properties.push(
            `Модификатор отдачи: ${formatModuleModifier(stats.recoilMultiplier)}`
        );

        properties.push(
            `Модификатор разброса: ${formatModuleModifier(stats.spreadMultiplier)}`
        );

        if (stats.effectiveSpread != null) {
            properties.push(
                `Угол разброса: ${Number(stats.effectiveSpread).toFixed(3)}°`
            );
        }

        if (stats.rateOfFire != null) {
            properties.push(
                `Скорострельность: ${stats.rateOfFire}`
            );
        }

        if (
            stats.magazineCapacity != null &&
            magazine == null
        ) {
            properties.push(
                `Вместимость магазина: ${stats.magazineCapacity}`
            );
        }

        properties.push("");

        properties.push(
            `УСТАНОВЛЕННЫЕ МОДУЛИ (${stats.moduleCount}/6)`
        );

        const installed =
            item.installedModules || [];

        if (installed.length === 0) {
            properties.push(
                "Нет установленных модулей"
            );
        } else {
            installed.forEach(part => {
                const kind =
                    weaponModuleNames[part.kind] ||
                    "Компонент";

                properties.push(
                    `${kind}: ${part.name}`
                );
            });
        }
    }

    return properties;
}

function showTooltip(item, event) {
    if (document.body.classList.contains("inventory-dragging")) return;
    elements.tooltipName.textContent = item.name;
    elements.tooltipDescription.textContent = "";
    const summary = [];
    if (item.quantity > 1) summary.push(`Количество: ${item.quantity} / ${item.maxStack}`);
    if (item.usesRemaining != null) summary.push(`Использований: ${item.usesRemaining}`);
    if (item.totalWeight != null) summary.push(`Вес: ${item.totalWeight.toFixed(2)} кг`);
    if (item.condition != null) summary.push(`Состояние: ${item.condition.toFixed(1)}%`);
    if (item.magazine) summary.push(`Заряд: ${item.magazine.count}/${item.magazine.capacity}`);
    elements.tooltipProperties.textContent = summary.join("\n");

    elements.tooltip.hidden = false;

    moveTooltip(event);
}

function moveTooltip(event) {
    if (elements.tooltip.hidden) {
        return;
    }

    const width =
        elements.tooltip.offsetWidth;

    const height =
        elements.tooltip.offsetHeight;

    const left = Math.max(
        4,
        Math.min(
            event.clientX + 18,
            window.innerWidth - width - 4
        )
    );

    const top = Math.max(
        4,
        Math.min(
            event.clientY + 18,
            window.innerHeight - height - 4
        )
    );

    elements.tooltip.style.left =
        `${left}px`;

    elements.tooltip.style.top =
        `${top}px`;
}

function hideTooltip() {
    elements.tooltip.hidden = true;
}

document.querySelectorAll("[data-filter]").forEach(button => {
    button.addEventListener("click", () => {
        activeFilter = button.dataset.filter;

        document.querySelectorAll("[data-filter]").forEach(other => {
            other.classList.toggle(
                "active",
                other === button
            );
        });

        hideTooltip();

        if (inventory) {
            renderSubcategories();
            renderBackpack();
        }
    });
});

document.querySelectorAll("[data-close]").forEach(button => {
    button.addEventListener("click", () => {
        hideTooltip();

        window.CefSharp?.PostMessage("close");
    });
});

document.addEventListener("contextmenu", event => {
    event.preventDefault();
});

document.addEventListener("dragstart", event => {
    event.preventDefault();
});

document.addEventListener("mouseleave", hideTooltip);

document.querySelectorAll(
    "[data-character-tab]"
).forEach(button => {
    button.addEventListener("click", () => {
        activeCharacterTab =
            button.dataset.characterTab;

        document.querySelectorAll(
            "[data-character-tab]"
        ).forEach(other => {
            other.classList.toggle(
                "active",
                other === button
            );
        });

        hideTooltip();

        if (inventory) {
            renderEquipment();
        }
    });
});
