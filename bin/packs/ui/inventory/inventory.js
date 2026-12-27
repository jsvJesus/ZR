"use strict";

const quickSlotKeys = ["5", "6", "7", "8", "9", "0"];

const elements = {
    root: document.documentElement,
    bagWindow: document.getElementById("inventory-window"),
    gearWindow: document.getElementById("character-window"),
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

let textures = {};
let inventory = null;
let activeCharacterTab = "equipment";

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
    const items = new Map(snapshot.backpack.map(item => [item.instanceId, item]));
    for (const item of snapshot.equippedItems) items.set(item.instanceId, item);
    snapshot.combatEquipment = Object.fromEntries(
        Object.entries(snapshot.equippedSlots).map(([slot, id]) => [slot, items.get(id)])
    );
    snapshot.quickSlots = snapshot.quickSlots.map(id => items.get(id) || null);
    window.restoreInventoryIcons?.(snapshot);
    inventory = snapshot;
    renderInventory();
};

function renderInventory() {
    if (!inventory) {
        return;
    }

    if (!elements.bagWindow.hidden) {
        renderBackpack();
        renderWeight();
    }
    if (!elements.gearWindow.hidden) {
        if (activeCharacterTab === "equipment") renderEquipment();
        if (activeCharacterTab === "characteristics") renderPlayerProfile();
    }
    renderQuickSlots();
    window.observeInventoryIcons?.();
}

function renderBackpack() {
    renderStorageGrid(elements.grid, inventory.backpack, inventory.columns,
        inventory.maxSlots, inventory.baseSlots, item => {
            const slot = createElement("div", "slot grid-item");
            slot.dataset.container = "backpack";
            renderItem(slot, item);
            return slot;
        });
    filterStorage(elements.grid, document.getElementById("inventory-count"));
    document.getElementById("auto-sort").checked = inventory.autoSort;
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
    if (item.typeId != null) slot.dataset.typeId = item.typeId;
    slot.inventoryItem = item;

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
        event => showTooltip(slot.inventoryItem, event)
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
    for (const key of ["credits", "gold"]) {
        const value = inventory.profile?.[key];
        document.getElementById("inventory-" + key).textContent =
            value == null ? "—" : Number(value).toLocaleString("ru-RU");
    }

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

    const bonus = inventory.backpackSlotBonus;
    elements.capacity.textContent = `${inventory.usedSlots} / ${inventory.maxSlots}` +
        (bonus ? ` (+${bonus})` : "");
    const kg = inventory.backpackWeightBonus;
    if (kg) elements.weight.textContent += ` (+${Number(kg.toFixed(2))})`;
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
    if (item.quantity > 1) summary.push(`Количество: ${item.quantity}` +
        (item.maxStack ? ` / ${item.maxStack}` : ""));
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

bindStorageFilters(elements.grid, document.getElementById("inventory-count"));

document.querySelectorAll("[data-close]").forEach(button => {
    button.addEventListener("click", () => {
        hideTooltip();

        postWidgetEvent(button.closest(".window") || elements.bagWindow, "close");
    });
});

document.addEventListener("contextmenu", event => {
    event.preventDefault();
});

document.addEventListener("dragstart", event => {
    event.preventDefault();
});

document.addEventListener("mouseleave", hideTooltip);
