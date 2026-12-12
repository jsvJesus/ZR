ALTER TABLE character_starter_appearance
    ADD COLUMN face_shape CHAR(32)
        CHARACTER SET ascii
        COLLATE ascii_bin
        NOT NULL
        DEFAULT '50505050505050505050505050005050',

    ADD COLUMN skin_color VARCHAR(7)
        CHARACTER SET ascii
        COLLATE ascii_bin
        NOT NULL DEFAULT 'default',

    ADD COLUMN eye_color VARCHAR(7)
        CHARACTER SET ascii
        COLLATE ascii_bin
        NOT NULL DEFAULT 'default',

    ADD CONSTRAINT chk_character_face_shape
        CHECK (
            face_shape REGEXP '^[0-9]{32}$'
        ),

    ADD CONSTRAINT chk_character_skin_color
        CHECK (
            skin_color IN (
                'default',
                'e4e4e4',
                'cfcfcf',
                'c0c0c0',
                'ccc8b5',
                'e7dcc9',
                'fddcb3',
                'f2d8bd',
                'f7d1b3',
                'e1d6ce',
                'd7c9bf',
                'cbb8ab',
                'c1ac9e'
            )
        ),

    ADD CONSTRAINT chk_character_eye_color
        CHECK (
            eye_color IN (
                'default',
                'bac7c9',
                '9aadaf',
                '799295',
                '62797b',
                '4a5c5e',
                '4d8091',
                '699eaf',
                '85bfd6',
                '98c2ae',
                '7cb198',
                '62977d',
                '63553d',
                '88755e',
                'b89d87'
            )
        );
