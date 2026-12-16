"use strict";

(() => {
    const emptyId = "00000000-0000-0000-0000-000000000000";
    let inspection = null;
    const requested = new Set();
    const visible = new IntersectionObserver(entries => {
        for (const entry of entries) {
            if (!entry.isIntersecting || !entry.target.isConnected) continue;
            const id = entry.target.dataset.instanceId;
            if (!id || requested.has(id)) continue;
            requested.add(id);
            send(id, false);
        }
    });

    function send(id, inspect, yaw = 0, pitch = 0, zoom = 1) {
        window.CefSharp?.PostMessage("visual:" + JSON.stringify({
            id, revision: inventory.revision, inspect, yaw, pitch, zoom
        }));
    }

    window.observeInventoryIcons = () => {
        visible.disconnect();
        requested.clear();
        if (!inventory || !document.body.classList.contains("inventory-window-open")) return;
        const targets = new Set([...inventory.backpack, ...Object.values(inventory.combatEquipment)]
            .filter(item => item?.installedModules?.length).map(item => item.instanceId));
        document.querySelectorAll(".slot[data-instance-id]").forEach(node => {
            if (targets.has(node.dataset.instanceId)) visible.observe(node);
        });
    };

    window.inventoryVisual = ({id, inspect, image}) => {
        if (inspect) {
            if (inspection?.id !== id) return;
            inspection.status.hidden = Boolean(image);
            if (image) inspection.image.src = image;
            else inspection.status.textContent = "Модель недоступна";
            return;
        }
        if (!image) return;
        const item = [...inventory.backpack, ...Object.values(inventory.equipment)]
            .find(value => value?.instanceId === id);
        if (!item) return;
        item.icon = image;
        document.querySelectorAll(".slot[data-instance-id]").forEach(node => {
            if (node.dataset.instanceId !== id) return;
            const icon = node.querySelector(".item-icon");
            if (icon) icon.src = image;
            else {
                node.querySelector(".missing-icon")?.remove();
                node.prepend(createImage(image, "item-icon"));
            }
        });
    };

    window.stopItemInspection = () => {
        if (!inspection) return;
        send(emptyId, true);
        inspection = null;
    };

    window.startItemInspection = (dialog, item, back) => {
        dialog.classList.add("inspecting");
        const stage = createElement("div", "inspection-stage");
        const image = createElement("img", "inspection-image");
        const status = createElement("span", "", "Загрузка модели…");
        const hint = createElement("span", "", "ЛКМ — вращать   ·   Колесо — масштаб");
        const close = createElement("button", "inventory-dialog-button", "Назад");
        const buttons = createElement("div", "inventory-dialog-buttons");
        buttons.append(hint, close);
        close.addEventListener("click", back);
        stage.append(image, status);
        dialog.replaceChildren(createElement("div", "inventory-dialog-title", item.name), stage, buttons);
        inspection = {id: item.instanceId, status, image};

        let yaw = 0, pitch = 0, zoom = 1, origin = null;
        const request = () => send(item.instanceId, true, yaw, pitch, zoom);
        stage.addEventListener("pointerdown", event => {
            if (event.button !== 0) return;
            stage.setPointerCapture(event.pointerId);
            origin = {x: event.clientX, y: event.clientY};
        });
        stage.addEventListener("pointermove", event => {
            if (!origin || !stage.hasPointerCapture(event.pointerId)) return;
            yaw = ((yaw + (event.clientX - origin.x) * .65 + 1620) % 360) - 180;
            pitch = Math.max(-90, Math.min(90, pitch + (event.clientY - origin.y) * .5));
            origin = {x: event.clientX, y: event.clientY};
            request();
        });
        stage.addEventListener("lostpointercapture", () => origin = null);
        stage.addEventListener("wheel", event => {
            event.preventDefault();
            zoom = Math.max(.5, Math.min(2, zoom * Math.exp(-event.deltaY * .0015)));
            request();
        }, {passive: false});
        request();
    };
})();
