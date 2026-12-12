"use strict";

(() => {
    const byId = id => document.getElementById(id);
    const panels = Object.freeze({ chat: "chat-panel", friends: "friends-panel", notifications: "notifications-panel", vip: "account-vip-panel" });
    let state = { language: "en", connected: false, player: null, chatMessages: [], chatRevision: 0, chatSendRevision: 0 };
    let opened = null;
    let opener = null;
    let channel = "global";
    let chatKey = "";
    let previewKey = "";
    let chatError = null;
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

    function setChatError(key = null) {
        chatError = key;
        const status = byId("chat-status");
        status.textContent = channel === "global" && key ? translate(key) : "";
        status.hidden = !status.textContent;
    }

    function receivedMessages() {
        if (!state.connected || !state.player || state.error || !Array.isArray(state.chatMessages)) return [];
        return state.chatMessages.filter(message => typeof message?.text === "string");
    }

    function messageRow(message) {
        const row = element("div", "chat-message");
        if (typeof message.author === "string" && message.author) row.append(element("strong", null, message.author + ": "));
        row.append(element("span", null, message.text));
        return row;
    }

    function close(restoreFocus = true) {
        if (!opened) return false;
        byId(panels[opened]).hidden = true;
        document.querySelectorAll("[data-panel]").forEach(button => button.setAttribute("aria-expanded", "false"));
        opened = null;
        byId("chat-preview").hidden = false;
        if (restoreFocus && opener?.isConnected) opener.focus();
        return true;
    }

    function open(name, button = null, nextChannel = null) {
        if (!Object.hasOwn(panels, name) || !state.player || state.error) return;
        close(false);
        if (nextChannel && ["global", "clan"].includes(nextChannel)) {
            if (nextChannel !== channel) setChatError();
            channel = nextChannel;
        }
        if (channel === "clan" && !hasClan()) channel = "global";
        opened = name;
        opener = button || document.activeElement;
        const panel = byId(panels[name]);
        panel.hidden = false;
        byId("chat-preview").hidden = name === "chat";
        document.querySelectorAll("[data-panel]").forEach(node => node.setAttribute("aria-expanded", String(node.dataset.panel === name)));
        if (name === "chat") { chatKey = ""; renderChat(); }
        if (name === "friends") renderFriends();
        if (name === "notifications") {
            notices.forEach(notice => notice.unread = false);
            renderNotifications();
        }
        const input = byId("chat-input");
        const focus = name === "chat"
            ? channel === "global" && !input.disabled ? input : byId(`${channel}-tab`)
            : panel.querySelector("input:not(:disabled), button:not(:disabled)");
        focus?.focus();
    }

    function renderChat() {
        const clan = hasClan();
        byId("clan-tab").hidden = !clan;
        if (!clan && channel === "clan") {
            channel = "global";
            setChatError();
        }
        document.querySelectorAll("[data-chat-channel]").forEach(button => {
            const selected = button.dataset.chatChannel === channel;
            button.setAttribute("aria-selected", String(selected));
            button.tabIndex = selected ? 0 : -1;
        });
        const log = byId("chat-log");
        log.setAttribute("aria-labelledby", `${channel}-tab`);
        byId("chat-panel").setAttribute("aria-labelledby", `${channel}-tab`);
        const key = JSON.stringify([state.chatRevision, state.language, channel, state.connected, state.chatAvailable, state.player?.name, state.error]);
        if (key !== chatKey) {
            const atBottom = log.scrollHeight - log.clientHeight - log.scrollTop < 30 || !chatKey;
            const oldScroll = log.scrollTop;
            chatKey = key;
            log.replaceChildren();
            const messages = channel === "global" ? receivedMessages() : [];
            for (const message of messages.slice(-100)) {
                log.append(messageRow(message));
            }
            if (!log.childElementCount) {
                log.append(element("p", "card-empty", translate(channel === "clan" ? "clanChatUnavailable" : state.chatAvailable && state.connected ? "chatEmpty" : "chatUnavailable")));
            }
            log.scrollTop = atBottom ? log.scrollHeight : oldScroll;
        }
        const writable = channel === "global" && state.chatAvailable === true && state.connected && !!state.player && !state.error;
        byId("chat-input").disabled = !writable;
        byId("chat-send").disabled = !writable || !!send;
        byId("chat-form").hidden = channel !== "global";
        byId("chat-input").placeholder = translate("chatMessage");
        setChatError(chatError);
        const nextPreviewKey = JSON.stringify([state.chatRevision, state.connected, state.player?.name, state.error]);
        if (nextPreviewKey !== previewKey) {
            previewKey = nextPreviewKey;
            byId("chat-preview").replaceChildren(...receivedMessages().slice(-3).map(messageRow));
        }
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
        const accountChanged = previous.player?.name !== next.player?.name;
        const sessionEnded = (previous.connected && !next.connected) || (next.error && !previous.error);
        if (accountChanged || sessionEnded) {
            clearTimeout(sendTimer);
            send = null;
            byId("chat-input").value = "";
            chatKey = "";
            previewKey = "";
            notices = [];
            channel = "global";
            setChatError();
            close(false);
        }
        if (next.connected && !previous.connected) addNotice("connectedNotice");
        if (next.player && !previous.player) addNotice("profileReadyNotice", next.player.name || "");
        if (next.characterError && next.characterError !== previous.characterError) addNotice("characterErrorNotice", translate(`creationError_${next.characterError}`));
        if (next.previewError && next.previewError !== previous.previewError) addNotice("previewErrorNotice");
        if (next.error && next.error !== previous.error) addNotice("connectionLost", next.error);
        if (send && next.chatSendRevision > send.revision) {
            clearTimeout(sendTimer);
            if (!next.chatError && byId("chat-input").value.trim() === send.text) byId("chat-input").value = "";
            setChatError(next.chatError || null);
            send = null;
        }
        if (language !== next.language) { language = next.language; renderDurations(); }
        if (!next.player || next.error) close(false);
        document.querySelectorAll("[data-panel]").forEach(button => { button.disabled = !next.player || !!next.error; });
        renderChat();
        renderFriends();
        renderNotifications();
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
            const nextChannel = button.dataset.chatChannel;
            if (nextChannel !== "global" && !(nextChannel === "clan" && hasClan())) return;
            channel = nextChannel;
            setChatError();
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
        if (event.key === "Enter" && !event.target.closest("input, textarea, button, select, [contenteditable]") && !document.querySelector(".modal:not([hidden])")) {
            event.preventDefault();
            open("chat", byId("chat-launch"), "global");
        }
        if (event.target.closest("[data-chat-channel]") && ["ArrowLeft", "ArrowRight", "Home", "End"].includes(event.key)) {
            event.preventDefault();
            const available = hasClan() ? ["global", "clan"] : ["global"];
            const index = available.indexOf(channel);
            channel = event.key === "Home" ? available[0] : event.key === "End" ? available.at(-1)
                : available[(index + (event.key === "ArrowRight" ? 1 : -1) + available.length) % available.length];
            setChatError();
            renderChat();
            byId(`${channel}-tab`).focus();
        }
    });
    byId("friend-search").addEventListener("input", renderFriends);
    byId("chat-form").addEventListener("submit", event => {
        event.preventDefault();
        const text = byId("chat-input").value.trim();
        if (send || channel !== "global" || !state.chatAvailable || !state.connected || !state.player || state.error) return;
        byId("chat-input").focus();
        if (!text || text.length > 160 || /[\u0000-\u001f\u007f]/.test(text)) {
            setChatError("chatSendRejected");
            return;
        }
        if (typeof window.CefSharp?.PostMessage !== "function") { setChatError("chatSendRejected"); return; }
        send = { revision: state.chatSendRevision, text };
        setChatError();
        renderChat();
        sendTimer = setTimeout(() => {
            send = null;
            setChatError("chatSendTimeout");
            renderChat();
        }, 8000);
        try {
            window.CefSharp.PostMessage("menu:chat:" + JSON.stringify({ text }));
        } catch {
            clearTimeout(sendTimer);
            send = null;
            setChatError("chatSendRejected");
            renderChat();
        }
    });

    window.MainMenuSocial = Object.freeze({ update, open, close, get isOpen() { return opened !== null; } });
})();
