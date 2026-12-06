CREATE TABLE characters
(
    id BIGINT NOT NULL AUTO_INCREMENT,
    account_id BIGINT NOT NULL,

    name VARCHAR(64) NOT NULL,
    name_key VARBINARY(256) NOT NULL,

    revision BIGINT NOT NULL DEFAULT 0,

    created_at DATETIME(6) NOT NULL,
    updated_at DATETIME(6) NOT NULL,
    last_login_at DATETIME(6) NULL,

    PRIMARY KEY (id),

    UNIQUE KEY uq_characters_name (name_key),

    KEY ix_characters_account (account_id),

    CONSTRAINT fk_characters_account
        FOREIGN KEY (account_id)
            REFERENCES accounts (id),

    CONSTRAINT chk_characters_revision
        CHECK (revision >= 0)
)
    ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci;

-- next

CREATE TABLE character_progress
(
    character_id BIGINT NOT NULL,

    level_number INT NOT NULL DEFAULT 1,
    experience BIGINT NOT NULL DEFAULT 0,

    faction VARCHAR(128) NOT NULL DEFAULT '',
    reputation VARCHAR(128) NOT NULL DEFAULT '',

    PRIMARY KEY (character_id),

    CONSTRAINT fk_character_progress_character
        FOREIGN KEY (character_id)
            REFERENCES characters (id),

    CONSTRAINT chk_character_progress_level
        CHECK (level_number >= 1),

    CONSTRAINT chk_character_progress_experience
        CHECK (experience >= 0)
)
    ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci;

-- next

CREATE TABLE character_wallets
(
    character_id BIGINT NOT NULL,

    credits BIGINT NOT NULL DEFAULT 0,
    gold BIGINT NOT NULL DEFAULT 0,

    PRIMARY KEY (character_id),

    CONSTRAINT fk_character_wallets_character
        FOREIGN KEY (character_id)
            REFERENCES characters (id),

    CONSTRAINT chk_character_wallets_credits
        CHECK (credits >= 0),

    CONSTRAINT chk_character_wallets_gold
        CHECK (gold >= 0)
)
    ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci;

-- next

CREATE TABLE character_states
(
    character_id BIGINT NOT NULL,

    map_id VARCHAR(128) NULL,

    position_x DOUBLE NULL,
    position_y DOUBLE NULL,
    position_z DOUBLE NULL,
    rotation_yaw DOUBLE NULL,

    is_alive TINYINT UNSIGNED NOT NULL DEFAULT 1,

    stats_version INT NOT NULL DEFAULT 1,
    stats_data JSON NOT NULL,

    saved_at DATETIME(6) NOT NULL,

    PRIMARY KEY (character_id),

    CONSTRAINT fk_character_states_character
        FOREIGN KEY (character_id)
            REFERENCES characters (id),

    CONSTRAINT chk_character_states_alive
        CHECK (is_alive IN (0, 1)),

    CONSTRAINT chk_character_states_version
        CHECK (stats_version > 0),

    CONSTRAINT chk_character_states_position
        CHECK
            (
            (
                map_id IS NULL
                    AND position_x IS NULL
                    AND position_y IS NULL
                    AND position_z IS NULL
                    AND rotation_yaw IS NULL
                )
                OR
            (
                map_id IS NOT NULL
                    AND position_x IS NOT NULL
                    AND position_y IS NOT NULL
                    AND position_z IS NOT NULL
                    AND rotation_yaw IS NOT NULL
                )
            )
)
    ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci;

-- next

CREATE TABLE character_cosmetics
(
    character_id BIGINT NOT NULL,
    skin_id INT NOT NULL,

    acquired_at DATETIME(6) NOT NULL,

    PRIMARY KEY (character_id, skin_id),

    CONSTRAINT fk_character_cosmetics_character
        FOREIGN KEY (character_id)
            REFERENCES characters (id)
)
    ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci;

-- next

CREATE TABLE character_appearance
(
    character_id BIGINT NOT NULL,
    selection_index INT NOT NULL,
    skin_id INT NOT NULL,

    PRIMARY KEY
        (character_id, selection_index),

    UNIQUE KEY uq_character_appearance_skin
        (character_id, skin_id),

    CONSTRAINT fk_character_appearance_owned_skin
        FOREIGN KEY (character_id, skin_id)
            REFERENCES character_cosmetics
                (character_id, skin_id),

    CONSTRAINT chk_character_appearance_index
        CHECK (selection_index >= 0)
)
    ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci;

-- next

CREATE TABLE character_effects
(
    id CHAR(36)
           CHARACTER SET ascii COLLATE ascii_bin NOT NULL,

    character_id BIGINT NOT NULL,

    effect_key VARCHAR(128) NOT NULL,

    applied_at DATETIME(6) NOT NULL,
    expires_at DATETIME(6) NULL,

    state_version INT NOT NULL DEFAULT 1,
    state_data JSON NOT NULL,

    PRIMARY KEY (id),

    KEY ix_character_effects_character
        (character_id),

    KEY ix_character_effects_expiration
        (expires_at),

    CONSTRAINT fk_character_effects_character
        FOREIGN KEY (character_id)
            REFERENCES characters (id),

    CONSTRAINT chk_character_effects_version
        CHECK (state_version > 0),

    CONSTRAINT chk_character_effects_expiration
        CHECK
            (
            expires_at IS NULL
                OR expires_at > applied_at
            )
)
    ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci;
