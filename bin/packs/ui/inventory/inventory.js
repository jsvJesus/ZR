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

function matchesFilter(item) {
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

function renderBackpack() {
    const scroll = document.getElementById(
        "inventory-scroll"
    );

    const scrollTop = scroll.scrollTop;

    elements.grid.replaceChildren();

    const items = inventory.backpack.filter(
        matchesFilter
    );

    for (let index = 0;
         index < inventory.maxSlots;
         index++) {
        const slot = createElement("div", "slot");

        slot.dataset.slotIndex = index;
        slot.dataset.container = "backpack";
        slot.classList.toggle("backpack-extension", index >= inventory.baseSlots);

        const item = items[index];

        if (item) {
            renderItem(slot, item);
        }

        elements.grid.appendChild(slot);
    }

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

    if (item.magazine != null) {
        const magazine = item.magazine;

        const counter = createElement(
            "span",
            "item-magazine-counter",
            `${magazine.count}/${magazine.capacity}`
        );

        if (magazine.count === 0) {
            counter.classList.add("magazine-empty");
        } else if (magazine.count >= magazine.capacity) {
            counter.classList.add("magazine-full");
        }

        slot.appendChild(counter);
    } else if (item.quantity > 1) {
        slot.appendChild(
            createElement(
                "span",
                "item-quantity",
                item.quantity
            )
        );
    } else if (item.usesRemaining !== null &&
               item.usesRemaining !== undefined) {
        slot.appendChild(
            createElement(
                "span",
                "item-quantity",
                item.usesRemaining
            )
        );
    }

    if (item.condition !== null &&
        item.condition !== undefined) {
        renderCondition(
            slot,
            item.condition
        );
    }

    slot.addEventListener("mouseenter", event => {
        showTooltip(item, event);
    });

    slot.addEventListener("mousemove", event => {
        moveTooltip(event);
    });

    slot.addEventListener("mouseleave", hideTooltip);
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

function showTooltip(item, event) {
    elements.tooltipName.textContent =
        item.name;

    elements.tooltipDescription.textContent =
        item.description || "";

    const properties = [
        `Количество: ${item.quantity}`
    ];

    if (item.canUse && item.useTime != null) {
        properties.push(
            `Время применения: ${Number(item.useTime).toFixed(1)} сек.`
        );
    }

    const totalWeight = item.totalWeight ??
        item.weaponStats?.totalWeight ??
        (item.unitWeight != null
            ? item.unitWeight * item.quantity
            : null);

    if (totalWeight != null) {
        properties.push(
            `Вес: ${Number(totalWeight).toFixed(2)} кг`
        );
    }

    if (item.condition !== null &&
        item.condition !== undefined) {
        properties.push(
            `Состояние: ${item.condition.toFixed(1)}%`
        );
    }

    if (item.usesRemaining !== null &&
        item.usesRemaining !== undefined) {
        properties.push(
            `Использований: ${item.usesRemaining}`
        );
    }

    if (item.magazine != null) {
        const magazine = item.magazine;

        properties.push(
            `Патроны: ${magazine.count} / ${magazine.capacity}`
        );

        if (magazine.ammoName) {
            properties.push(
                `Боеприпасы: ${magazine.ammoName}`
            );
        } else {
            properties.push(
                "Магазин пуст"
            );
        }
    }

    const stats = item.weaponStats;

    if (stats) {
        properties.push("");

        properties.push(
            `Установлено модулей: ${stats.moduleCount} / 6`
        );

        properties.push(
            `Отдача: ${(stats.recoilMultiplier * 100).toFixed(1)}%`
        );

        properties.push(
            `Разброс: ${(stats.spreadMultiplier * 100).toFixed(1)}%`
        );

        if (stats.effectiveSpread != null) {
            properties.push(
                `Угол разброса: ${stats.effectiveSpread.toFixed(3)}°`
            );
        }

        if (stats.magazineCapacity != null) {
            properties.push(
                `Вместимость магазина: ${stats.magazineCapacity}`
            );
        }
    }

    elements.tooltipProperties.textContent =
        properties.join("\n");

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
