"use strict";

(() => {
    const byId = id => document.getElementById(id);
    const panels = Object.freeze({ chat: "chat-panel", friends: "friends-panel", notifications: "notifications-panel", vip: "account-vip-panel" });
    let state = { language: "en", connected: false, player: null, chatMessages: [], chatRevision: 0, chatSendRevision: 0 };
    let opened = null;
    let opener = null;
    let channel = "global";
    let chatKey = "";
    let language = "";
    let selectedDuration = 30;
    let send = null;
    let sendTimer = null;
    let noticeSequence = 0;
    let notices = [];
    const translate = key => window.MainMenuTranslate(state.language, key);
    const hasClan = () => typeof state.player?.clanName === "string" && state.player.clanName.trim().length > 0;

    function element(tag, className, text) {
        const node = document.createElement(tag);
        if (className) node.className = className;
        if (text !== undefined) node.textContent = text;
        return node;
    }

    function close(restoreFocus = true) {
        if (!opened) return false;
        byId(panels[opened]).hidden = true;
        document.querySelectorAll("[data-panel]").forEach(button => button.setAttribute("aria-expanded", "false"));
        opened = null;
        if (restoreFocus && opener?.isConnected) opener.focus();
        return true;
    }

    function open(name, button = null, nextChannel = null) {
        if (!Object.hasOwn(panels, name) || !state.player || state.error) return;
        close(false);
        if (nextChannel && ["system", "global", "clan"].includes(nextChannel)) {
            if (nextChannel !== channel) byId("chat-status").textContent = "";
            channel = nextChannel;
        }
        if (channel === "clan" && !hasClan()) channel = "global";
        opened = name;
        opener = button || document.activeElement;
        const panel = byId(panels[name]);
        panel.hidden = false;
        document.querySelectorAll("[data-panel]").forEach(node => node.setAttribute("aria-expanded", String(node.dataset.panel === name)));
        if (name === "chat") { chatKey = ""; renderChat(); }
        if (name === "friends") renderFriends();
        if (name === "notifications") {
            notices.forEach(notice => notice.unread = false);
            renderNotifications();
        }
        const focus = name === "chat" && channel === "global" ? byId("chat-input") : panel.querySelector("input:not(:disabled), button:not(:disabled)");
        focus?.focus();
    }

    function renderChat() {
        const clan = hasClan();
        byId("clan-tab").hidden = !clan;
        byId("clan-chat-button").hidden = !clan;
        if (!clan && channel === "clan") {
            channel = "global";
            byId("chat-status").textContent = "";
        }
        document.querySelectorAll("[data-chat-channel]").forEach(button => {
            const selected = button.dataset.chatChannel === channel;
            button.setAttribute("aria-selected", String(selected));
            button.tabIndex = selected ? 0 : -1;
        });
        const log = byId("chat-log");
        log.setAttribute("aria-labelledby", `${channel}-tab`);
        const systemKey = channel === "system" ? JSON.stringify(state.systemMessages || []) : "";
        const key = `${state.chatRevision}:${state.language}:${channel}:${state.connected}:${systemKey}`;
        if (key !== chatKey) {
            const atBottom = log.scrollHeight - log.clientHeight - log.scrollTop < 30 || !chatKey;
            const oldScroll = log.scrollTop;
            chatKey = key;
            log.replaceChildren();
            const messages = channel === "global" ? state.chatMessages || [] : channel === "system" ? state.systemMessages || [] : [];
            for (const message of messages.slice(-100)) {
                if (typeof message?.text !== "string") continue;
                const row = element("div", "chat-message");
                if (typeof message.author === "string" && message.author) row.append(element("strong", null, message.author + ": "));
                row.append(element("span", null, message.text));
                log.append(row);
            }
            if (!log.childElementCount) {
                log.append(element("p", "card-empty", translate(channel === "system" ? "systemChatEmpty" : channel === "clan" ? "clanChatUnavailable" : state.chatAvailable ? "chatEmpty" : "chatUnavailable")));
            }
            log.scrollTop = atBottom ? log.scrollHeight : oldScroll;
        }
        const writable = channel === "global" && state.chatAvailable === true && state.connected;
        byId("chat-input").disabled = !writable;
        byId("chat-send").disabled = !writable || !!send;
        byId("chat-form").hidden = channel !== "global";
        byId("chat-input").placeholder = translate("chatMessage");
        if (channel !== "global") byId("chat-status").textContent = translate(channel === "system" ? "systemChatDescription" : "clanChatUnavailable");
    }

    function renderFriends() {
        const list = byId("friends-list");
        const friends = Array.isArray(state.friends) ? state.friends : null;
        const query = byId("friend-search").value.trim().toLocaleLowerCase(state.language);
        byId("friend-search").placeholder = translate("friendSearchPlaceholder");
        byId("friends-count").textContent = friends ? String(friends.filter(friend => friend.online === true).length) : "—";
        list.replaceChildren();
        for (const friend of friends || []) {
            if (typeof friend?.name !== "string" || !friend.name.toLocaleLowerCase(state.language).includes(query)) continue;
            const row = element("div", "friend-row");
            row.setAttribute("role", "listitem");
            row.append(element("strong", null, friend.name), element("span", friend.online ? "friend-online" : "muted", translate(friend.online ? "friendOnline" : "friendOffline")));
            list.append(row);
        }
        if (!list.childElementCount) list.append(element("p", "card-empty", translate(friends ? "friendsEmpty" : "friendsUnavailable")));
    }

    function addNotice(key, detail = "") {
        notices.unshift({ id: ++noticeSequence, key, detail, time: Date.now(), unread: opened !== "notifications" });
        notices = notices.slice(0, 50);
    }

    function renderNotifications() {
        byId("notification-count").textContent = String(notices.filter(notice => notice.unread).length);
        const list = byId("notifications-list");
        list.replaceChildren();
        for (const notice of notices) {
            const row = element("article", "notification-row");
            row.setAttribute("role", "listitem");
            row.append(element("strong", null, translate(notice.key)));
            if (notice.detail) row.append(element("p", null, notice.detail));
            row.append(element("time", null, new Intl.DateTimeFormat(state.language === "ru" ? "ru-RU" : "en-US", { hour: "2-digit", minute: "2-digit" }).format(notice.time)));
            list.append(row);
        }
        if (!notices.length) list.append(element("p", "card-empty", translate("notificationsEmpty")));
        document.querySelector("[data-clear-notifications]").disabled = !notices.length;
    }

    function renderDurations() {
        const group = byId("vip-duration-options");
        group.replaceChildren();
        for (const days of [1, 3, 7, 30, 90, 180, 365]) {
            const button = element("button", "vip-duration");
            button.dataset.vipDays = String(days);
            button.append(element("strong", null, String(days)), element("span", null, translate("vipDays")));
            button.setAttribute("aria-pressed", String(days === selectedDuration));
            group.append(button);
        }
    }

    function update(next) {
        const previous = state;
        state = next;
        if (!next.connected || (previous.player?.name && next.player?.name !== previous.player.name)) {
            clearTimeout(sendTimer);
            send = null;
            byId("chat-input").value = "";
            chatKey = "";
            if (previous.connected && !next.connected) close(false);
            if (previous.player?.name && next.player?.name !== previous.player.name) notices = [];
        }
        if (next.connected && !previous.connected) addNotice("connectedNotice");
        if (next.player && !previous.player) addNotice("profileReadyNotice", next.player.name || "");
        if (next.characterError && next.characterError !== previous.characterError) addNotice("characterErrorNotice", translate(`creationError_${next.characterError}`));
        if (next.previewError && next.previewError !== previous.previewError) addNotice("previewErrorNotice");
        if (next.error && next.error !== previous.error) addNotice("connectionLost", next.error);
        if (send && next.chatSendRevision > send.revision) {
            clearTimeout(sendTimer);
            if (!next.chatError && byId("chat-input").value.trim() === send.text) byId("chat-input").value = "";
            byId("chat-status").textContent = next.chatError ? translate(next.chatError) : "";
            send = null;
        }
        if (language !== next.language) { language = next.language; renderDurations(); }
        if (!next.player || next.error) close(false);
        document.querySelectorAll("[data-panel]").forEach(button => { button.disabled = !next.player || !!next.error; });
        renderChat();
        renderFriends();
        renderNotifications();
        const last = next.chatMessages?.at(-1);
        byId("chat-preview").textContent = last && typeof last.text === "string" ? `${last.author}: ${last.text}` : translate("chatOpenHint");
    }

    document.addEventListener("click", event => {
        const button = event.target.closest("button");
        if (button?.disabled) return;
        if (button?.dataset.panel) {
            const name = button.dataset.panel;
            const nextChannel = button.dataset.chatOpen;
            if (opened === name && (!nextChannel || nextChannel === channel)) close();
            else open(name, button, nextChannel);
            return;
        }
        if (button?.hasAttribute("data-close-panel")) { close(); return; }
        if (button?.dataset.chatChannel) {
            channel = button.dataset.chatChannel;
            byId("chat-status").textContent = "";
            renderChat();
            return;
        }
        if (button?.dataset.vipDays) {
            selectedDuration = Number(button.dataset.vipDays);
            renderDurations();
            byId("vip-duration-options").querySelector(`[data-vip-days="${selectedDuration}"]`)?.focus();
            return;
        }
        if (button?.hasAttribute("data-clear-notifications")) { notices = []; renderNotifications(); return; }
        if (opened && !event.target.closest(".social-flyout")) close(false);
    });

    document.addEventListener("keydown", event => {
        if (event.key === "Enter" && !event.target.closest("input, textarea, button") && !document.querySelector(".modal:not([hidden])")) {
            event.preventDefault();
            open("chat");
        }
        if (event.target.closest(".chat-tabs") && ["ArrowLeft", "ArrowRight"].includes(event.key)) {
            event.preventDefault();
            const available = hasClan() ? ["system", "global", "clan"] : ["system", "global"];
            const index = available.indexOf(channel);
            channel = available[(index + (event.key === "ArrowRight" ? 1 : -1) + available.length) % available.length];
            renderChat();
            byId(`${channel}-tab`).focus();
        }
    });
    byId("friend-search").addEventListener("input", renderFriends);
    byId("chat-form").addEventListener("submit", event => {
        event.preventDefault();
        const text = byId("chat-input").value.trim();
        if (send || channel !== "global" || !state.chatAvailable || !state.connected) return;
        if (!text || text.length > 160 || /[\u0000-\u001f\u007f]/.test(text)) {
            byId("chat-status").textContent = translate("chatSendRejected");
            return;
        }
        if (typeof window.CefSharp?.PostMessage !== "function") return;
        send = { revision: state.chatSendRevision, text };
        byId("chat-status").textContent = "";
        renderChat();
        window.CefSharp.PostMessage("menu:chat:" + JSON.stringify({ text }));
        sendTimer = setTimeout(() => {
            send = null;
            byId("chat-status").textContent = translate("chatSendTimeout");
            renderChat();
        }, 8000);
    });

    window.MainMenuSocial = Object.freeze({ update, open, close, get isOpen() { return opened !== null; } });
})();
