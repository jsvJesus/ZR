ALTER TABLE character_progress
    ADD COLUMN faction_prestige BIGINT NOT NULL DEFAULT 0,
    ADD COLUMN faction_reputation INT NOT NULL DEFAULT 0,

    ADD CONSTRAINT chk_character_faction_prestige
        CHECK (
            faction_prestige >= 0
            AND faction_prestige <= 1000000000
        ),

    ADD CONSTRAINT chk_character_faction_reputation
        CHECK (
            faction_reputation >= -30000
            AND faction_reputation <= 30000
        );
