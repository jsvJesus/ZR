"use strict";

(() => {
    const logos = Object.freeze({
        wind: "factions/wind_logo.png",
        order: "factions/order_logo.png",
        syndicate: "factions/syndicate_logo.png"
    });

    const fallbackLogo = "icons/shield.png";

    function logoFor(id) {
        return Object.hasOwn(logos, id)
            ? logos[id]
            : fallbackLogo;
    }

    function createLogo(element, id, className) {
        const image = element("img", className);

        image.src = logoFor(id);
        image.alt = "";
        image.draggable = false;

        image.addEventListener("error", () => {
            if (!image.getAttribute("src")
                .endsWith(fallbackLogo)) {
                image.src = fallbackLogo;
            }
        });

        return image;
    }

    function localized(value, language) {
        return value?.[language] ??
            value?.en ??
            "";
    }

    function render(root, context) {
        let currentContext = context;
        let selectedId = null;
        let lastRenderKey = null;
        let ownerId = null;

        function draw(next) {
            currentContext = next;

            const {
                element,
                translate,
                format,
                state
            } = next;

            const profile = state.player?.faction;

            const catalog = Array.isArray(state.creationCatalog)
                ? state.creationCatalog
                : [];

            const currentId = profile?.id ?? null;

            if (ownerId !== currentId) {
                ownerId = currentId;
                selectedId = currentId;
            }

            if (!catalog.some(item => item.id === selectedId)) {
                selectedId = currentId ??
                    catalog[0]?.id ??
                    null;
            }

            const renderKey = JSON.stringify([
                selectedId,
                profile,
                catalog
            ]);

            if (lastRenderKey === renderKey) {
                return;
            }

            lastRenderKey = renderKey;

            root.replaceChildren();

            if (!state.connected || !profile || !catalog.length) {
                root.append(
                    element(
                        "p",
                        "screen-note",
                        translate("factionDataUnavailable")
                    )
                );

                return;
            }

            const layout = element(
                "div",
                "factions-layout"
            );

            const sidebar = element(
                "aside",
                "factions-sidebar"
            );

            sidebar.append(
                element(
                    "h2",
                    "factions-section-heading",
                    translate("factionList")
                )
            );

            for (const faction of catalog) {
                const current = faction.id === currentId;
                const active = faction.id === selectedId;

                const button = element(
                    "button",
                    "faction-list-item"
                );

                button.type = "button";
                button.dataset.factionId = faction.id;

                button.classList.toggle(
                    "is-active",
                    active
                );

                button.classList.toggle(
                    "is-current",
                    current
                );

                button.setAttribute(
                    "aria-pressed",
                    String(active)
                );

                const content = element(
                    "span",
                    "faction-list-content"
                );

                const status = current
                    ? "factionCurrent"
                    : faction.availableAtCreation
                        ? "factionStarter"
                        : "factionLocked";

                content.append(
                    element(
                        "strong",
                        "faction-list-name",
                        localized(
                            faction.name,
                            state.language
                        )
                    ),

                    element(
                        "span",
                        "faction-list-status",
                        translate(status)
                    )
                );

                button.append(
                    createLogo(
                        element,
                        faction.id,
                        "faction-list-logo"
                    ),
                    content
                );

                button.addEventListener("click", () => {
                    selectedId = faction.id;

                    draw(currentContext);

                    const selected = Array.from(
                        root.querySelectorAll(
                            "[data-faction-id]"
                        )
                    ).find(item =>
                        item.dataset.factionId === selectedId
                    );

                    selected?.focus();
                });

                sidebar.append(button);
            }

            const future = element(
                "section",
                "faction-future"
            );

            future.append(
                element(
                    "strong",
                    null,
                    translate("factionsFuture")
                ),

                element(
                    "p",
                    null,
                    translate("factionsFutureDescription")
                )
            );

            sidebar.append(future);

            const selected = catalog.find(
                item => item.id === selectedId
            );

            layout.append(sidebar);

            if (!selected) {
                root.append(layout);

                return;
            }

            const details = element(
                "section",
                "faction-details"
            );

            const current = selected.id === currentId;

            const heading = element(
                "header",
                "faction-details-header"
            );

            const identity = element(
                "div",
                "faction-details-identity"
            );

            identity.append(
                element(
                    "h2",
                    null,
                    localized(
                        selected.name,
                        state.language
                    )
                ),

                element(
                    "span",
                    current
                        ? "faction-current-label"
                        : "faction-available-label",
                    translate(
                        current
                            ? "factionCurrent"
                            : selected.availableAtCreation
                                ? "factionStarter"
                                : "factionLocked"
                    )
                )
            );

            heading.append(
                createLogo(
                    element,
                    selected.id,
                    "faction-details-logo"
                ),
                identity
            );

            details.append(heading);

            const description = element(
                "section",
                "faction-information"
            );

            description.append(
                element(
                    "h3",
                    null,
                    translate("factionAbout")
                ),

                element(
                    "p",
                    null,
                    localized(
                        selected.description,
                        state.language
                    )
                ),

                element(
                    "h3",
                    null,
                    translate("factionVisualStyle")
                ),

                element(
                    "p",
                    null,
                    localized(
                        selected.style,
                        state.language
                    )
                )
            );

            const colors = element(
                "div",
                "faction-palette"
            );

            for (const color of selected.colors ?? []) {
                if (!/^#?[0-9a-f]{6}$/i.test(color.hex)) {
                    continue;
                }

                const swatch = element(
                    "span",
                    "faction-palette-color"
                );

                const hex = color.hex.startsWith("#")
                    ? color.hex
                    : `#${color.hex}`;

                swatch.style.backgroundColor = hex;

                swatch.title = localized(
                    color.name,
                    state.language
                );

                swatch.setAttribute(
                    "aria-label",
                    swatch.title
                );

                colors.append(swatch);
            }

            description.append(colors);
            details.append(description);

            if (current) {
                renderProgress(
                    details,
                    next,
                    profile
                );

                renderReputation(
                    details,
                    next,
                    profile
                );
            } else {
                const locked = element(
                    "section",
                    "faction-transfer"
                );

                locked.append(
                    element(
                        "h3",
                        null,
                        translate("factionMembership")
                    ),

                    element(
                        "p",
                        null,
                        translate(
                            selected.availableAtCreation
                                ? "factionTransferDescription"
                                : "factionLockedDescription"
                        )
                    )
                );

                const button = element(
                    "button",
                    "action-button",
                    translate("factionTransferUnavailable")
                );

                button.type = "button";
                button.disabled = true;

                locked.append(button);
                details.append(locked);
            }

            layout.append(details);
            root.append(layout);
        }

        draw(context);

        return draw;
    }

    function renderProgress(
        root,
        context,
        faction
    ) {
        const {
            element,
            translate,
            format
        } = context;

        const section = element(
            "section",
            "faction-progression"
        );

        section.append(
            element(
                "h3",
                null,
                translate("factionProgression")
            )
        );

        const stats = element(
            "div",
            "faction-stat-grid"
        );

        const rankName = faction.rank
            ? translate(faction.rank)
            : translate("rankUnknown");

        addStat(
            stats,
            context,
            "factionRank",
            rankName
        );

        addStat(
            stats,
            context,
            "factionStage",
            `${format(faction.stage)} / ${format(faction.maxStage)}`
        );

        addStat(
            stats,
            context,
            "prestigeShort",
            format(faction.prestige)
        );

        addStat(
            stats,
            context,
            "factionNextRank",
            faction.nextRank
                ? translate(faction.nextRank)
                : translate("factionMaximumRank")
        );

        section.append(stats);

        const value = faction.prestige;
        const minimum = faction.currentRankPrestige;
        const maximum = faction.prestigeRequired;

        let percent = 0;

        if (maximum === null &&
            faction.stage === faction.maxStage) {
            percent = 100;
        } else if (
            Number.isFinite(value) &&
            Number.isFinite(minimum) &&
            Number.isFinite(maximum) &&
            maximum > minimum
        ) {
            percent = Math.max(
                0,
                Math.min(
                    100,
                    (value - minimum) /
                    (maximum - minimum) * 100
                )
            );
        }

        const progressHeading = element(
            "div",
            "faction-progress-heading"
        );

        progressHeading.append(
            element(
                "span",
                null,
                translate("factionRankProgress")
            ),

            element(
                "strong",
                null,
                maximum === null
                    ? translate("factionMaximumRank")
                    : `${format(value)} / ${format(maximum)}`
            )
        );

        const track = element(
            "div",
            "faction-progress-track"
        );

        const fill = element(
            "span",
            "faction-progress-fill"
        );

        fill.style.width = `${percent}%`;

        track.setAttribute(
            "role",
            "progressbar"
        );

        track.setAttribute(
            "aria-label",
            translate("factionRankProgress")
        );

        track.setAttribute(
            "aria-valuemin",
            "0"
        );

        track.setAttribute(
            "aria-valuemax",
            "100"
        );

        track.setAttribute(
            "aria-valuenow",
            String(Math.round(percent))
        );

        track.append(fill);

        const stages = element(
            "div",
            "faction-rank-stages"
        );

        for (let index = 1;
             index <= faction.maxStage;
             index++) {
            const stage = element(
                "span",
                "faction-rank-stage",
                String(index)
            );

            stage.classList.toggle(
                "is-unlocked",
                index <= faction.stage
            );

            stage.classList.toggle(
                "is-current",
                index === faction.stage
            );

            stages.append(stage);
        }

        section.append(
            progressHeading,
            track,
            stages
        );

        root.append(section);
    }

    function renderReputation(
        root,
        context,
        faction
    ) {
        const {
            element,
            translate,
            state
        } = context;

        const section = element(
            "section",
            "faction-reputation"
        );

        section.append(
            element(
                "h3",
                null,
                translate("factionReputation")
            )
        );

        const reputation = faction.reputation;

        if (!Number.isInteger(reputation)) {
            section.append(
                element(
                    "p",
                    null,
                    translate("factionDataUnavailable")
                )
            );

            root.append(section);

            return;
        }

        const reputationName = faction.reputationKey
            ? translate(faction.reputationKey)
            : "—";

        const locale = state.language === "ru"
            ? "ru-RU"
            : "en-US";

        const valueText =
            reputation > 0
                ? `+${reputation.toLocaleString(locale)}`
                : reputation.toLocaleString(locale);

        const heading = element(
            "div",
            "faction-reputation-heading"
        );

        const status = element(
            "strong",
            "faction-reputation-status",
            reputationName
        );

        status.dataset.relation =
            reputation < 0
                ? "negative"
                : reputation > 0
                    ? "positive"
                    : "neutral";

        heading.append(
            status,
            element("strong", null, valueText)
        );

        const scale = element(
            "div",
            "faction-reputation-scale"
        );

        const marker = element(
            "span",
            "faction-reputation-marker"
        );

        const percent = Math.max(
            0,
            Math.min(
                100,
                (reputation + 30000) /
                60000 * 100
            )
        );

        marker.style.left = `${percent}%`;

        scale.append(marker);

        scale.setAttribute(
            "role",
            "meter"
        );

        scale.setAttribute(
            "aria-label",
            translate("factionReputation")
        );

        scale.setAttribute(
            "aria-valuemin",
            "-30000"
        );

        scale.setAttribute(
            "aria-valuemax",
            "30000"
        );

        scale.setAttribute(
            "aria-valuenow",
            String(reputation)
        );

        scale.setAttribute(
            "aria-valuetext",
            `${reputationName}: ${valueText}`
        );

        const labels = element(
            "div",
            "faction-reputation-labels"
        );

        labels.append(
            element(
                "span",
                null,
                translate("reputationHatred")
            ),

            element(
                "span",
                null,
                translate("reputationNeutral")
            ),

            element(
                "span",
                null,
                translate("reputationAlliance")
            )
        );

        section.append(
            heading,
            scale,
            labels
        );

        root.append(section);
    }

    function addStat(
        root,
        context,
        label,
        value
    ) {
        const { element, translate } = context;

        const item = element(
            "div",
            "faction-stat"
        );

        item.append(
            element(
                "span",
                null,
                translate(label)
            ),

            element(
                "strong",
                null,
                value
            )
        );

        root.append(item);
    }

    window.MainMenuFactions = Object.freeze({
        logoFor,
        createLogo,
        render
    });
})();
