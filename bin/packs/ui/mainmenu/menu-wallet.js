"use strict";

(() => {
    function render(page, root, context) {
        const { element, translate } = context;
        const exchange = page === "exchange";
        const panel = element("section", "wallet-screen");
        panel.append(element("h2", null, translate(exchange ? "convertSilver" : "topUp")));
        const balances = element("div", "wallet-balances");
        for (const [key, image] of [["gold", "gold"], ["silver", "credits"]]) {
            const row = element("div", "wallet-balance");
            const icon = element("img");
            icon.src = `currency/${image}.png`;
            icon.alt = "";
            const amount = element("strong");
            amount.dataset.walletBalance = key;
            row.append(icon, element("span", null, translate(key)), amount);
            balances.append(row);
        }
        panel.append(balances);
        const label = element("label", "wallet-input-label", translate("goldAmount"));
        const input = element("input");
        input.id = `${page}-amount`;
        input.type = "number";
        input.min = "1";
        input.step = "1";
        input.inputMode = "numeric";
        input.value = "1";
        label.htmlFor = input.id;
        panel.append(label, input);
        if (exchange) {
            const result = element("div", "exchange-result");
            result.append(element("span", null, translate("silverReceived")), element("strong", null, "—"));
            panel.append(result, element("p", "muted", translate("exchangeRateUnavailable")));
        }
        const action = element("button", "action-button", translate(exchange ? "convert" : "topUp"));
        action.disabled = true;
        panel.append(action, element("p", "card-note", translate(exchange ? "exchangeUnavailable" : "topUpUnavailable")));
        root.append(panel);
        return next => {
            root.querySelectorAll("[data-wallet-balance]").forEach(node => {
                node.textContent = next.format(next.state.player?.[node.dataset.walletBalance]);
            });
            // The requested revision contains UI only: no rate or balance mutation.
        };
    }

    window.MainMenuWallet = Object.freeze({ render });
})();
