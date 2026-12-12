"use strict";

(() => {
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
            (value.role >= 0 && value.role <= 2) &&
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

    function renderVip() {
        const panel = byId("account-vip-panel");
        const status = byId("vip-status");
        const remaining = byId("vip-remaining");
        const purchase = byId("vip-purchase");

        // Visibility belongs to the flyout controller; entitlement ticks must not open it.
        if (!hasPlayer) panel.hidden = true;
        const toggle = byId("vip-toggle");
        const buttonStatus = byId("vip-button-status");
        toggle.disabled = !hasPlayer;
        buttonStatus.hidden = true;
        buttonStatus.textContent = "";
        toggle.title = translate("vip");
        toggle.setAttribute("aria-label", translate("vip"));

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
        buttonStatus.textContent = translate("vipActive");
        buttonStatus.hidden = false;
        toggle.title = status.textContent + " · " + remaining.textContent;
        toggle.setAttribute("aria-label", toggle.title);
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

        renderVip();
    }

    window.MainMenuAccountAccess = Object.freeze({
        update
    });

    window.setInterval(renderVip, 1000);
})();
