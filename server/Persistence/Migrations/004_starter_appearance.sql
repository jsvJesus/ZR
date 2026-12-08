-- Starter attire is a persisted visual selection, separate from owned inventory/cosmetics.
CREATE TABLE character_starter_appearance
(
    character_id BIGINT NOT NULL,
    torso_type INT NOT NULL,
    legs_type INT NOT NULL,
    boots_type INT NOT NULL,
    torso_color VARCHAR(32) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    legs_color VARCHAR(32) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    boots_color VARCHAR(32) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,

    PRIMARY KEY (character_id),

    CONSTRAINT fk_character_starter_appearance_character
        FOREIGN KEY (character_id) REFERENCES characters (id),

    CONSTRAINT chk_character_starter_appearance_types
        CHECK (torso_type > 0 AND legs_type > 0 AND boots_type > 0)
)
    ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci;
