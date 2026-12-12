ALTER TABLE character_starter_appearance
    ADD COLUMN hair_type INT NOT NULL DEFAULT 0,
    ADD COLUMN beard_type INT NOT NULL DEFAULT 0,
    ADD COLUMN mustache_type INT NOT NULL DEFAULT 0,
    ADD COLUMN hair_color CHAR(6)
        CHARACTER SET ascii
        COLLATE ascii_bin
        NOT NULL DEFAULT '534a40',

    ADD CONSTRAINT chk_character_hair_type
        CHECK (
            hair_type IN (
                0,
                10600,
                10601,
                10602,
                10603,
                10604
            )
        ),

    ADD CONSTRAINT chk_character_beard_type
        CHECK (
            beard_type IN (
                0,
                10900,
                10901,
                10902
            )
        ),

    ADD CONSTRAINT chk_character_mustache_type
        CHECK (
            mustache_type IN (
                0,
                10800,
                10801,
                10802
            )
        ),

    ADD CONSTRAINT chk_character_hair_color
        CHECK (
            hair_color IN (
                'e1e0e0',
                'c1b9ae',
                '9b8e7d',
                '796d5e',
                '534a40',
                '515253',
                '2a2a2a',
                '161616',
                '261807',
                '31271b',
                '5a412e',
                'a5653a',
                'ce9964',
                'f1dda0',
                'a48f64'
            )
        );
