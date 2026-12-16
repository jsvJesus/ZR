"use strict";

(function () {
    const menu = createElement(
        "div",
        "inventory-context"
    );

    const modal = createElement(
        "div",
        "inventory-modal"
    );

    const notice = createElement(
        "div",
        "inventory-notice"
    );

    menu.hidden = true;
    modal.hidden = true;
    notice.hidden = true;

    document.body.append(
        menu,
        modal,
        notice
    );

    let pointer = null;
    let ghost = null;
    let lastClick = null;
    let pending = null;

    let requestId = 0;
    let noticeTimer = null;

    function sendCommand(action, sourceId, data = {}) {
        if (!inventory ||
            !sourceId ||
            pending) {
            return;
        }

        if (!window.CefSharp?.PostMessage) {
            showNotice(
                "Игровой интерфейс не подключён."
            );

            return;
        }

        const command = {
            requestId: ++requestId,
            revision: inventory.revision,
            action: action,
            sourceId: sourceId,
            targetId: null,
            slot: -1,
            sourceSlot: -1,
            quantity: 0,
            sourceStorageId: inventory.storageId,
            destinationStorageId: inventory.storageId,
            ...data
        };

        pending = {
            id: command.requestId,
            result: null,
            timer: null
        };

        pending.timer = setTimeout(() => {
            if (pending?.id === command.requestId) {
                clearPending();

                showNotice(
                    "Нет ответа от игровой системы."
                );
            }
        }, 25000);

        hideTooltip();
        closeMenu();

        try {
            window.CefSharp.PostMessage(
                "inventory:" +
                JSON.stringify(command)
            );
        } catch {
            clearPending();

            showNotice(
                "Не удалось отправить команду."
            );
        }
    }

    window.requestLootAction = function (
        action,
        sourceId,
        containerId, lootRevision
    ) {
        if (
            action !== "takeLoot" &&
            action !== "takeAllLoot"
        ) {
            return;
        }

        sendCommand(
            action,
            sourceId,
            {
                targetId: containerId,
                sourceStorageId: containerId,
                lootRevision
            }
        );
    };

    window.toggleHood = typeId => sendCommand("toggleHood", inventory.storageId, {slot: typeId});

    window.requestAppearance = function (typeId) {
        sendCommand(
            "customizeAppearance",
            "00000000-0000-0000-0000-000000000000",
            {
                slot: typeId
            }
        );
    };

    function clearPending() {
        if (!pending) {
            return;
        }

        clearTimeout(pending.timer);

        pending = null;
    }

    window.inventoryCommandResult = function (result) {
        if (!pending ||
            result.requestId !== pending.id) {
            return;
        }

        if (!result.ok) {
            clearPending();

            showNotice(
                result.message ||
                "Операция отклонена."
            );

            return;
        }

        pending.result = result;

        completePending();
    };

    function completePending() {
        if (!pending?.result ||
            !inventory) {
            return;
        }

        if (inventory.revision >=
            pending.result.revision) {
            clearPending();
        }
    }

    const originalUpdateInventory =
        window.updateInventory;

    window.updateInventory = function (snapshot) {
        cancelInteraction();

        const previous = inventory?.combatEquipment;
        originalUpdateInventory(snapshot);

        if (previous) {
            for (const [slot, item] of Object.entries(snapshot.combatEquipment)) {
                if (!item || previous[slot]?.instanceId === item.instanceId) continue;
                document.querySelector(`#equipment-slots [data-slot-id="${slot}"]`)
                    ?.classList.add("just-equipped");
            }
        }

        completePending();
    };

    window.cancelInventoryInteraction =
        cancelInteraction;

    function showNotice(message) {
        clearTimeout(noticeTimer);

        notice.textContent = message;
        notice.hidden = false;

        noticeTimer = setTimeout(() => {
            notice.hidden = true;
        }, 3000);
    }

    function getSlot(node) {
        if (!(node instanceof Element)) {
            return null;
        }

        return node.closest(
            ".slot[data-container]"
        );
    }

    function slotAt(x, y) {
        return getSlot(
            document.elementFromPoint(x, y)
        );
    }

    function readSlot(slot) {
        if (!slot || !inventory) {
            return null;
        }

        const container =
            slot.dataset.container;

        const id =
            slot.dataset.instanceId || null;

        const index = Number(
            container === "equipment"
                ? slot.dataset.slotId
                : slot.dataset.slotIndex
        );

        let item = null;
        let module = null;
        let weaponId = null;

        switch (container) {
            case "backpack":
                item = inventory.backpack.find(
                    value => value.instanceId === id
                );

                break;

            case "equipment":
                item = inventory.equipment[index];

                break;

            case "quick":
                item = inventory.quickSlots[index];

                break;

            case "weapon-module": {
                const weaponSlot =
                    Number(slot.dataset.weaponSlot);

                const weapon =
                    inventory.weaponModules?.[weaponSlot];

                weaponId =
                    weapon?.weaponId || null;

                module = weapon?.slots.find(
                    value => value.kind === index
                );

                item = module?.item || null;

                break;
            }
        }

        if (item?.instanceId !== id) {
            item = null;
        }

        return {
            node: slot,
            container,
            id,
            index,
            item,
            module,
            weaponId
        };
    }

    function hasFreeSlots() {
        return inventory.usedSlots <
               inventory.maxSlots;
    }

    function canEquip(item, slotId) {
        return item?.isEnabled &&
               item.quantity === 1 &&
               item.allowedSlots.includes(slotId);
    }

    function getDropCommand(
        source,
        target
    ) {
        if (!source?.item ||
            !target ||
            target.container === "gadget") {
            return null;
        }

        if (source.node === target.node && target.container !== "backpack") {
            return null;
        }

        if (source.container === "backpack" &&
            source.item.itemClass === "Ammo" &&
            target.item?.magazine != null &&
            (
                target.container === "backpack" ||
                target.container === "weapon-module" ||
                target.container === "equipment"
            )) {
            const magazine = target.item.magazine;

            if (magazine.ammoTypeId != null &&
                magazine.ammoTypeId !== source.item.typeId) {
                return null;
            }

            const ownerId =
                target.container === "weapon-module"
                    ? target.weaponId
                    : target.item.instanceId;

            if (!ownerId) {
                return null;
            }

            return {
                action: "loadMagazine",
                targetId: ownerId,
                quantity: source.item.quantity
            };
        }

        if (source.container === "weapon-module") {
            if (target.container !== "backpack" ||
                !source.weaponId ||
                !source.module?.canDetach ||
                !hasFreeSlots()) {
                return null;
            }

            return {
                action: "detachWeaponModule",
                targetId: source.weaponId,
                slot: source.index
            };
        }

        if (target.container === "weapon-module") {
            if (source.container !== "backpack" ||
                !target.weaponId ||
                source.item.itemClass !== "Part" ||
                !source.item.isEnabled ||
                source.item.quantity !== 1 ||
                !target.module?.compatibleTypeIds?.includes(
                    source.item.typeId
                )) {
                return null;
            }

            if (target.index === 3 &&
                source.item.magazine != null) {
                return {
                    action: "replaceWeaponMagazine",
                    targetId: target.weaponId,
                    slot: target.index
                };
            }

            if (target.item) {
                return null;
            }

            return {
                action: "attachWeaponModule",
                targetId: target.weaponId,
                slot: target.index
            };
        }

        if (source.container === "quick") {
            if (target.container === "quick") {
                return {
                    action: "swapQuick",
                    sourceSlot: source.index,
                    slot: target.index
                };
            }

            if (target.container === "backpack") {
                return {
                    action: "clearQuick",
                    slot: source.index
                };
            }

            return null;
        }

        if (target.container === "quick") {
            if (!source.item.isEnabled ||
                source.item.itemClass === "Weapon" ||
                source.item.wearableCategory === "Customization") {
                return null;
            }

            return {
                action: "assignQuick",
                slot: target.index
            };
        }

        if (target.container === "equipment") {
            if (!canEquip(
                    source.item,
                    target.index) ||
                source.id === target.id) {
                return null;
            }

            return {
                action: "equip",
                slot: target.index
            };
        }

        if (target.container !== "backpack" || !pointer?.dragging) return null;

        const item = source.item;
        const {left, top, step} = gridMetrics();
        const rotated = pointer.rotated;
        const position = {
            x: Math.round((pointer.left - left) / step),
            y: Math.round((pointer.top - top) / step),
            rotated
        };
        const rect = gridRect(item, position);
        const other = target.id && source.id !== target.id ? target.item : null;
        const cells = source.container === "equipment" && source.index === 127
            ? inventory.baseSlots : inventory.maxSlots;
        let command = null;
        if (source.container === "equipment") {
            if (gridFits(rect, cells, []) && inventory.backpack.every(existing => {
                const r = gridRect(existing);
                return (r.y + r.height - 1) * inventory.columns + r.x + r.width <= cells;
            })) command = {action: "unequip", slot: source.index, position};
        } else if (source.container === "backpack") {
            if (other && other.typeId === item.typeId && other.quantity < other.maxStack &&
                other.condition === item.condition && other.usesRemaining === item.usesRemaining) {
                command = {action: "merge", targetId: other.instanceId};
            } else if (gridFits(rect, cells, [source.id])) {
                command = {action: "move", position};
            } else if (other && position.x === other.position.x && position.y === other.position.y) {
                const reverse = gridRect(other, {...item.position, rotated: other.position.rotated});
                const skip = [source.id, other.instanceId];
                if (!rectanglesOverlap(rect, reverse) && gridFits(rect, cells, skip) &&
                    gridFits(reverse, cells, skip)) {
                    command = {action: "swap", targetId: other.instanceId, position};
                }
            }
        }
        if (ghost && command?.action !== "merge") {
            ghost.style.left = left + position.x * step + "px";
            ghost.style.top = top + position.y * step + "px";
        }
        return command;
    }

    function createGhost(item) {
        const node = createElement(
            "div",
            "inventory-drag-ghost"
        );

        if (item.icon) {
            node.appendChild(
                createImage(
                    item.icon,
                    "item-icon"
                )
            );
        } else {
            node.appendChild(
                createElement(
                    "span",
                    "missing-icon",
                    item.name
                )
            );
        }

        if (item.quantity > 1) {
            node.appendChild(
                createElement(
                    "span",
                    "item-quantity",
                    item.quantity
                )
            );
        }

        document.body.appendChild(node);

        return node;
    }

    function moveGhost(x, y) {
        if (!ghost) {
            return;
        }

        const {step, gap} = gridMetrics();
        const shape = gridShape(pointer.source.item, pointer.rotated);
        const width = shape.width * step - gap;
        const height = shape.height * step - gap;
        pointer.clientX = x;
        pointer.clientY = y;
        pointer.left = x - pointer.fx * width;
        pointer.top = y - pointer.fy * height;
        Object.assign(ghost.style, {
            left: pointer.left + "px", top: pointer.top + "px",
            width: width + "px", height: height + "px"
        });
        orientGridIcon(ghost, pointer.rotated);
    }

    window.rotateInventoryItem = () => {
        if (!pointer?.dragging || !pointer.source.item.grid.canRotate ||
            !["backpack", "equipment"].includes(pointer.source.container)) return;
        pointer.rotated = !pointer.rotated;
        const {fx, fy, clientX, clientY} = pointer;
        pointer.fx = pointer.rotated ? 1 - fy : fy;
        pointer.fy = pointer.rotated ? fx : 1 - fx;
        moveGhost(clientX, clientY);
        highlightTarget(pointer);
    };

    document.addEventListener("keydown", event => {
        if (!event.repeat && event.code === "KeyR") window.rotateInventoryItem();
        if (event.code === "Escape") cancelInteraction();
    });

    document.getElementById("inventory-scroll").addEventListener("scroll", () => {
        if (!pointer?.dragging) return;
        moveGhost(pointer.clientX, pointer.clientY);
        highlightTarget(pointer);
    });

    function startDrag(event) {
        if (!pointer || pointer.dragging) {
            return;
        }

        pointer.dragging = true;

        lastClick = null;

        pointer.source.node.classList.add(
            "drag-source"
        );

        document.body.classList.add(
            "inventory-dragging"
        );

        hideTooltip();
        closeMenu();

        ghost = createGhost(
            pointer.source.item
        );

        moveGhost(
            event.clientX,
            event.clientY
        );

        highlightSlots(
            pointer.source
        );
    }

    function highlightSlots(source) {
        document.querySelectorAll(
            ".slot[data-container]"
        ).forEach(node => {
            if (node.dataset.container === "backpack") return;
            const target = readSlot(node);

            node.classList.toggle(
                "drop-allowed",
                Boolean(
                    getDropCommand(
                        source,
                        target
                    )
                )
            );
        });
    }

    function highlightTarget(event) {
        document.querySelectorAll(
            ".drop-target, .drop-forbidden"
        ).forEach(node => {
            node.classList.remove(
                "drop-target",
                "drop-forbidden"
            );
        });

        const slot = slotAt(
            event.clientX,
            event.clientY
        );

        const target = readSlot(slot);

        const valid = getDropCommand(pointer.source, target);
        ghost.classList.toggle("valid", Boolean(valid));
        ghost.classList.toggle("invalid", !valid);
        ghost.dataset.action = ({merge: "Объединить", swap: "Обменять"})[valid?.action] || "";
        if (target && (target.container !== "backpack" || valid?.action === "merge")) {
            target.node.classList.add(valid ? "drop-target" : "drop-forbidden");
        }
    }

    function releasePointer() {
        const previous = pointer;

        pointer = null;

        if (previous) {
            try {
                if (previous.source.node.hasPointerCapture(
                        previous.pointerId)) {
                    previous.source.node.releasePointerCapture(
                        previous.pointerId
                    );
                }
            } catch {
                // Захват уже освобождён браузером.
            }
        }

        if (ghost) {
            ghost.remove();

            ghost = null;
        }

        document.body.classList.remove(
            "inventory-dragging"
        );

        document.querySelectorAll(
            ".drag-source, " +
            ".drop-allowed, " +
            ".drop-target, " +
            ".drop-forbidden"
        ).forEach(node => {
            node.classList.remove(
                "drag-source",
                "drop-allowed",
                "drop-target",
                "drop-forbidden"
            );
        });

        hideTooltip();
    }

    function cancelInteraction() {
        releasePointer();

        lastClick = null;

        closeMenu();
        closeModal();
    }

    function handleDefaultAction(source) {
        if (source.container === "weapon-module") {
            if (source.module?.canDetach &&
                source.weaponId) {
                sendCommand(
                    "detachWeaponModule",
                    source.id,
                    {
                        targetId: source.weaponId,
                        slot: source.index
                    }
                );
            } else {
                showNotice(
                    "Невозможно снять модуль."
                );
            }

            return;
        }

        if (source.item.canUse &&
            (source.container === "backpack" ||
                source.container === "quick")) {
            sendCommand(
                "use",
                source.id
            );

            return;
        }

        if (source.container === "backpack" &&
            source.item.allowedSlots.length > 0) {
            sendCommand(
                "autoEquip",
                source.id
            );

            return;
        }

        if (source.container === "equipment") {
            sendCommand(
                "unequip",
                source.id,
                {
                    slot: source.index
                }
            );
        }
    }

    function handleItemClick(source, event) {
        const now = performance.now();

        const isDoubleClick =
            lastClick &&
            lastClick.id === source.id &&
            lastClick.container === source.container &&
            lastClick.index === source.index &&
            now - lastClick.time <= 400 &&
            Math.hypot(
                event.clientX - lastClick.x,
                event.clientY - lastClick.y
            ) <= 8;

        if (isDoubleClick) {
            lastClick = null;

            handleDefaultAction(source);

            return;
        }

        lastClick = {
            id: source.id,
            container: source.container,
            index: source.index,
            time: now,
            x: event.clientX,
            y: event.clientY
        };
    }

    document.addEventListener(
        "pointerdown",
        event => {
            if (!modal.hidden) {
                return;
            }

            if (menu.contains(event.target)) {
                return;
            }

            closeMenu();

            if (event.button !== 0 ||
                pending ||
                pointer) {
                return;
            }

            const source = readSlot(
                getSlot(event.target)
            );

            if (!source?.item) {
                return;
            }

            const bounds = source.node.getBoundingClientRect();
            pointer = {
                rotated: source.container === "backpack" && source.item.position.rotated,
                fx: (event.clientX - bounds.left) / bounds.width,
                fy: (event.clientY - bounds.top) / bounds.height,
                source: source,
                pointerId: event.pointerId,
                x: event.clientX,
                y: event.clientY,
                dragging: false
            };

            try {
                source.node.setPointerCapture(
                    event.pointerId
                );
            } catch {
                // Win32 также удерживает захват мыши.
            }

            event.preventDefault();
        },
        true
    );

    document.addEventListener(
        "pointermove",
        event => {
            if (!pointer ||
                pointer.pointerId !== event.pointerId) {
                return;
            }

            if (!pointer.dragging) {
                const distance = Math.hypot(
                    event.clientX - pointer.x,
                    event.clientY - pointer.y
                );

                if (distance < 5) {
                    return;
                }

                startDrag(event);
            }

            moveGhost(
                event.clientX,
                event.clientY
            );

            highlightTarget(event);

            hideTooltip();
        },
        true
    );

    document.addEventListener(
        "pointerup",
        event => {
            if (event.button === 2) {
                if (!pending &&
                    !pointer &&
                    modal.hidden &&
                    !menu.contains(event.target)) {
                    const source = readSlot(
                        slotAt(
                            event.clientX,
                            event.clientY
                        )
                    );

                    if (source?.item) {
                        lastClick = null;

                        openContextMenu(
                            source,
                            event.clientX,
                            event.clientY
                        );
                    }
                }

                return;
            }

            if (event.button !== 0 ||
                !pointer ||
                pointer.pointerId !== event.pointerId) {
                return;
            }

            const source = pointer.source;

            const dragging = pointer.dragging;

            const target = readSlot(
                slotAt(
                    event.clientX,
                    event.clientY
                )
            );

            if (dragging) moveGhost(event.clientX, event.clientY);
            const command = dragging ? getDropCommand(source, target) : null;
            releasePointer();

            if (dragging) {
                if (!command) {
                    if (target &&
                        target.node !== source.node) {
                        showNotice(
                            "Предмет нельзя переместить в этот слот."
                        );
                    }

                    return;
                }

                const {
                    action,
                    ...data
                } = command;

                sendCommand(
                    action,
                    source.id,
                    data
                );

                return;
            }

            if (target?.node === source.node) {
                handleItemClick(
                    source,
                    event
                );
            }
        },
        true
    );

    document.addEventListener(
        "pointercancel",
        cancelInteraction
    );

    document.addEventListener(
        "lostpointercapture",
        event => {
            if (pointer &&
                pointer.pointerId === event.pointerId) {
                cancelInteraction();
            }
        }
    );

    window.addEventListener(
        "blur",
        cancelInteraction
    );

    document.addEventListener(
        "contextmenu",
        event => event.preventDefault()
    );

    function closeMenu() {
        menu.hidden = true;

        menu.replaceChildren();
    }

    function positionMenu(x, y) {
        menu.hidden = false;

        const left = Math.max(
            4,
            Math.min(
                x,
                window.innerWidth -
                menu.offsetWidth - 4
            )
        );

        const top = Math.max(
            4,
            Math.min(
                y,
                window.innerHeight -
                menu.offsetHeight - 4
            )
        );

        menu.style.left = `${left}px`;
        menu.style.top = `${top}px`;
    }

    function addMenuTitle(text) {
        menu.appendChild(
            createElement(
                "div",
                "inventory-context-title",
                text
            )
        );
    }

    function addMenuButton(text, action) {
        const button = createElement(
            "button",
            "inventory-context-button",
            text
        );

        button.addEventListener("click", () => {
            closeMenu();

            action();
        });

        menu.appendChild(button);
    }

    function openContextMenu(source, x, y) {
        closeMenu();
        hideTooltip();

        const item = source.item;

        addMenuTitle(item.name);

        if (item.canToggleHood) {
            addMenuButton(item.hoodRaised ? "Снять капюшон" : "Надеть капюшон",
                () => window.toggleHood(item.typeId));
        }

        if (item.magazine != null &&
            item.magazine.count > 0 &&
            (
                source.container === "backpack" ||
                source.container === "weapon-module" ||
                source.container === "equipment"
            )) {
            const ownerId =
                source.container === "weapon-module"
                    ? source.weaponId
                    : source.id;

            if (ownerId) {
                addMenuButton(
                    "Извлечь патроны",
                    () => sendCommand(
                        "unloadMagazine",
                        ownerId
                    )
                );
            }
        }

        if (source.container === "weapon-module") {
            if (source.module?.canDetach &&
                source.weaponId) {
                addMenuButton(
                    "Снять модуль",
                    () => sendCommand(
                        "detachWeaponModule",
                        source.id,
                        {
                            targetId: source.weaponId,
                            slot: source.index
                        }
                    )
                );
            } else {
                addMenuTitle(
                    "Снятие недоступно"
                );
            }

            addMenuButton("Информация", () => openInfoDialog(item));
            positionMenu(x, y);

            return;
        }

        if (item.canUse &&
            (source.container === "backpack" ||
                source.container === "quick")) {
            addMenuButton(
                "Использовать",
                () => sendCommand(
                    "use",
                    source.id
                )
            );
        }

        if (source.container === "backpack") {
            if (item.flaskCapacity && item.usesRemaining < item.flaskCapacity && item.condition !== 0) {
                addMenuButton("Наполнить флягу", () => sendCommand("fillFlask", source.id));
            }

            if (item.canDrop) {
                addMenuButton(
                    "Выбросить",
                    () => sendCommand(
                        "dropItem",
                        source.id
                    )
                );
            }

            if (item.allowedSlots.length > 0) {
                const customization = item.wearableCategory === "Customization";
                addMenuButton(
                    customization
                        ? "Надеть"
                        : "Экипировать",
                    () => sendCommand(
                        "autoEquip",
                        item.instanceId
                    )
                );
            }

            if (item.maxStack > 1 &&
                item.quantity > 1 &&
                hasFreeSlots()) {
                addMenuButton(
                    "Разделить",
                    () => openSplitDialog(item)
                );
            }
        }

        if (source.container === "equipment") {
			if (item.itemClass === "Weapon") {
				addMenuButton(
					"Выбрать оружие",
					() => sendCommand(
						"selectWeapon",
						source.id
					)
				);
			}
            addMenuButton(
                "Снять",
                () => sendCommand(
                    "unequip",
                    source.id,
                    {
                        slot: source.index
                    }
                )
            );
        }

        if (source.container === "quick") {
            addMenuButton(
                "Убрать из быстрого доступа",
                () => sendCommand(
                    "clearQuick",
                    source.id,
                    {
                        slot: source.index
                    }
                )
            );
        } else if (
            item.isEnabled &&
            item.itemClass !== "Weapon" &&
            item.wearableCategory !== "Customization"
        ) {
            addMenuButton(
                "В быстрый слот",
                () => openQuickMenu(
                    source,
                    x,
                    y
                )
            );
        }

        addMenuButton(
            "Информация",
            () => openInfoDialog(item)
        );

        positionMenu(x, y);
    }

    function openQuickMenu(source, x, y) {
        closeMenu();

        addMenuTitle(
            "Выберите быстрый слот"
        );

        const selection = createElement(
            "div",
            "inventory-quick-selection"
        );

        inventory.quickSlots.forEach(
            (item, index) => {
                const button = createElement(
                    "button",
                    "",
                    quickSlotKeys[index]
                );

                button.classList.toggle(
                    "occupied",
                    Boolean(item)
                );

                button.addEventListener(
                    "click",
                    () => sendCommand(
                        "assignQuick",
                        source.id,
                        {
                            slot: index
                        }
                    )
                );

                selection.appendChild(button);
            }
        );

        menu.appendChild(selection);

        positionMenu(x, y);
    }

    function closeModal() {
        window.stopItemInspection?.();
        modal.hidden = true;

        modal.replaceChildren();
    }

    function createDialog(title) {
        closeModal();
        closeMenu();
        hideTooltip();

        const dialog = createElement(
            "div",
            "inventory-dialog"
        );

        dialog.appendChild(
            createElement(
                "div",
                "inventory-dialog-title",
                title
            )
        );

        modal.appendChild(dialog);

        modal.hidden = false;

        return dialog;
    }

    function dialogButton(text, action) {
        const button = createElement(
            "button",
            "inventory-dialog-button",
            text
        );

        button.addEventListener(
            "click",
            action
        );

        return button;
    }

    function openSplitDialog(item) {
        if (item.quantity < 2 ||
            !hasFreeSlots()) {
            return;
        }

        const dialog = createDialog(
            "Разделение предметов"
        );

        dialog.appendChild(
            createElement(
                "div",
                "inventory-dialog-description",
                item.name
            )
        );

        const maximum =
            item.quantity - 1;

        let quantity = 1;

        const control = createElement(
            "div",
            "inventory-split-control"
        );

        const decrease = createElement(
            "button",
            "",
            "−"
        );

        const increase = createElement(
            "button",
            "",
            "+"
        );

        const value = createElement(
            "div",
            "inventory-split-value",
            quantity
        );

        const slider = createElement(
            "input",
            "inventory-split-slider"
        );

        slider.type = "range";
        slider.min = "1";
        slider.max = String(maximum);
        slider.step = "1";
        slider.value = "1";

        const summary = createElement(
            "div",
            "inventory-split-summary"
        );

        function updateQuantity(next) {
            quantity = Math.max(
                1,
                Math.min(
                    maximum,
                    Math.trunc(next)
                )
            );

            value.textContent = quantity;

            slider.value = String(quantity);

            decrease.disabled = quantity <= 1;

            increase.disabled =
                quantity >= maximum;

            summary.textContent =
                `Останется: ${item.quantity - quantity}` +
                ` / Отделится: ${quantity}`;
        }

        decrease.addEventListener(
            "click",
            () => updateQuantity(quantity - 1)
        );

        increase.addEventListener(
            "click",
            () => updateQuantity(quantity + 1)
        );

        slider.addEventListener(
            "input",
            () => updateQuantity(
                Number(slider.value)
            )
        );

        control.append(
            decrease,
            value,
            increase
        );

        dialog.append(
            control,
            slider,
            summary
        );

        const buttons = createElement(
            "div",
            "inventory-dialog-buttons"
        );

        buttons.append(
            dialogButton(
                "Отмена",
                closeModal
            ),
            dialogButton(
                "Разделить",
                () => {
                    closeModal();

                    sendCommand(
                        "split",
                        item.instanceId,
                        {
                            quantity: quantity
                        }
                    );
                }
            )
        );

        dialog.appendChild(buttons);

        updateQuantity(1);
    }

    function showSortPreview(automatic) {
        if (!inventory || pending) return;
        if (!inventory.sortPreview) {
            showNotice("Не удалось разместить все предметы. Раскладка сохранена.");
            return;
        }
        const dialog = createDialog(automatic ? "Включить автосортировку?" : "Сортировка по размеру");
        const preview = createElement("div", "sort-grid");
        preview.style.gridTemplateColumns = `repeat(${inventory.columns}, 44px)`;
        for (let index = 0; index < inventory.maxSlots; index++) {
            const cell = createElement("div", "sort-cell");
            cell.style.gridColumn = index % inventory.columns + 1;
            cell.style.gridRow = Math.floor(index / inventory.columns) + 1;
            preview.appendChild(cell);
        }
        for (const item of inventory.backpack) {
            const node = createElement("div", "sort-item");
            placeGridItem(node, item, inventory.sortPreview[item.instanceId]);
            node.title = item.name;
            if (item.icon) node.appendChild(createImage(item.icon, "item-icon"));
            else node.textContent = item.name;
            preview.appendChild(node);
        }
        const buttons = createElement("div", "inventory-dialog-buttons");
        buttons.append(dialogButton("Отмена", closeModal), dialogButton("Применить", () => {
            closeModal();
            sendCommand(automatic ? "autoSort" : "sort", inventory.storageId);
        }));
        dialog.append(preview, buttons);
    }

    document.getElementById("sort-preview").addEventListener("click", () => {
        showSortPreview(inventory?.autoSort);
    });
    document.getElementById("auto-sort").addEventListener("change", event => {
        event.target.checked = Boolean(inventory?.autoSort);
        if (!inventory || pending) return;
        if (inventory.autoSort) sendCommand("manualSort", inventory.storageId);
        else showSortPreview(true);
    });

    function openInfoDialog(item) {
        const dialog = createDialog(
            item.name
        );

        dialog.classList.add("item-details");
        const artwork = createElement("div", "details-artwork");
        if (item.icon) artwork.appendChild(createImage(item.icon, "details-icon"));
        if (item.hasModel && ["backpack", "equipment", "quick"].some(container =>
            document.querySelector(`[data-container="${container}"][data-instance-id="${item.instanceId}"]`))) {
            const inspect = dialogButton("Осмотреть в 3D", () => {
                startItemInspection(dialog, item, () => openInfoDialog(item));
            });
            artwork.appendChild(inspect);
        }
        dialog.appendChild(artwork);
        const properties = itemProperties(item);
        if (item.description) properties.push("", item.description);

        dialog.appendChild(
            createElement(
                "div",
                "inventory-dialog-description",
                properties.join("\n")
            )
        );

        const buttons = createElement(
            "div",
            "inventory-dialog-buttons"
        );

        buttons.appendChild(
            dialogButton(
                "Закрыть",
                closeModal
            )
        );

        dialog.appendChild(buttons);
    }

    modal.addEventListener(
        "click",
        event => {
            if (event.target === modal) {
                closeModal();
            }
        }
    );
})();
