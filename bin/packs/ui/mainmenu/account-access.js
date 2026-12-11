"use strict";

(() => {
    const roleNames = Object.freeze({
        0: "rolePlayer",
        1: "roleModerator",
        2: "roleAdmin"
    });

    const roleClasses = Object.freeze({
        0: "role-player",
        1: "role-moderator",
        2: "role-admin"
    });

    const byId = id => document.getElementById(id);

    let language = "en";
    let access = null;
    let hasPlayer = false;
    let snapshotKey = "";
    let receivedAt = 0;

    const translate = key =>
        window.MainMenuTranslate(language, key);

    function isValidAccess(value) {
        return value !== null &&
            typeof value === "object" &&
            Number.isInteger(value.role) &&
            Object.hasOwn(roleNames, value.role) &&
            typeof value.isBetaTester === "boolean" &&
            Number.isSafeInteger(value.serverUnixSeconds) &&
            value.serverUnixSeconds > 0 &&
            value.serverUnixSeconds <= 253402300799 &&
            Number.isSafeInteger(value.vipExpiresAtUnixSeconds) &&
            value.vipExpiresAtUnixSeconds >= 0 &&
            value.vipExpiresAtUnixSeconds <= 253402300799;
    }

    function serverTime() {
        if (!access) {
            return null;
        }

        const elapsed = Math.max(
            0,
            (performance.now() - receivedAt) / 1000
        );

        return access.serverUnixSeconds + elapsed;
    }

    function formatDuration(seconds) {
        const total = Math.max(
            0,
            Math.floor(seconds)
        );

        const days = Math.floor(total / 86400);
        const hours = Math.floor(total % 86400 / 3600);
        const minutes = Math.floor(total % 3600 / 60);
        const remainder = total % 60;

        const pad = value =>
            String(value).padStart(2, "0");

        const parts = [];

        if (days > 0) {
            parts.push(`${days}${translate("timeDays")}`);
        }

        parts.push(`${pad(hours)}${translate("timeHours")}`);
        parts.push(`${pad(minutes)}${translate("timeMinutes")}`);
        parts.push(`${pad(remainder)}${translate("timeSeconds")}`);

        return parts.join(" ");
    }

    function renderRole() {
        const container = byId("account-role-line");
        const role = byId("account-role");
        const beta = byId("account-beta-tester");

        container.hidden = !hasPlayer;

        role.className = "account-role";
        beta.hidden = true;

        if (!hasPlayer) {
            role.textContent = "";
            return;
        }

        if (!access) {
            role.textContent = translate("dataUnavailable");
            return;
        }

        role.textContent = translate(
            roleNames[access.role]
        );

        role.classList.add(
            roleClasses[access.role]
        );

        beta.hidden = !access.isBetaTester;
        beta.textContent = translate("roleBetaTester");
    }

    function renderVip() {
        const panel = byId("account-vip-panel");
        const status = byId("vip-status");
        const remaining = byId("vip-remaining");
        const purchase = byId("vip-purchase");

        // Visibility belongs to the flyout controller; entitlement ticks must not open it.
        if (!hasPlayer) panel.hidden = true;
        const toggle = byId("vip-toggle");
        toggle.disabled = !hasPlayer;

        purchase.disabled = true;
        purchase.textContent = translate("buyVip");
        purchase.title = translate("vipPurchaseUnavailable");

        panel.classList.remove("vip-active");
        toggle.classList.remove("vip-active");

        remaining.textContent = "";
        remaining.hidden = true;

        if (!hasPlayer) {
            status.textContent = "";
            return;
        }

        if (!access) {
            status.textContent = translate("dataUnavailable");
            return;
        }

        if (access.vipExpiresAtUnixSeconds === 0) {
            status.textContent = translate("vipInactive");
            return;
        }

        const seconds = Math.max(
            0,
            access.vipExpiresAtUnixSeconds - serverTime()
        );

        if (seconds <= 0) {
            status.textContent = translate("vipExpired");
            return;
        }

        panel.classList.add("vip-active");
        toggle.classList.add("vip-active");

        status.textContent = translate("vipActive");

        remaining.hidden = false;
        remaining.textContent = formatDuration(seconds);
    }

    function render() {
        renderRole();
        renderVip();
    }

    function update(state) {
        language = state.language === "ru"
            ? "ru"
            : "en";

        hasPlayer = state.connected === true &&
            state.player !== null &&
            state.player !== undefined &&
            !state.error;

        const nextAccess =
            hasPlayer && isValidAccess(state.accountAccess)
                ? state.accountAccess
                : null;

        const nextKey = JSON.stringify(nextAccess);

        if (nextKey !== snapshotKey) {
            snapshotKey = nextKey;
            access = nextAccess;
            receivedAt = performance.now();
        }

        render();
    }

    window.MainMenuAccountAccess = Object.freeze({
        update
    });

    window.setInterval(renderVip, 1000);
})();
