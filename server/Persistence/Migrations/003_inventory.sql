CREATE TABLE item_containers
(
    id BIGINT NOT NULL AUTO_INCREMENT,

    character_id BIGINT NOT NULL,

    container_kind TINYINT UNSIGNED NOT NULL,

    base_slots INT NOT NULL,

    revision BIGINT NOT NULL DEFAULT 0,

    created_at DATETIME(6) NOT NULL,
    updated_at DATETIME(6) NOT NULL,

    PRIMARY KEY (id),

    UNIQUE KEY uq_item_containers_character_kind
        (character_id, container_kind),

    UNIQUE KEY uq_item_containers_id_kind
        (id, container_kind),

    CONSTRAINT fk_item_containers_character
        FOREIGN KEY (character_id)
            REFERENCES characters (id),

    CONSTRAINT chk_item_containers_kind
        CHECK (container_kind IN (1, 2)),

    CONSTRAINT chk_item_containers_slots
        CHECK (base_slots > 0),

    CONSTRAINT chk_item_containers_revision
        CHECK (revision >= 0)
)
    ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci;

-- next

CREATE TABLE item_instances
(
    instance_id CHAR(36)
                    CHARACTER SET ascii COLLATE ascii_bin NOT NULL,

    container_id BIGINT NOT NULL,

    type_id INT NOT NULL,
    quantity INT NOT NULL DEFAULT 1,

    condition_value DOUBLE NULL,
    uses_remaining INT NULL,

    ammo_type_id INT NULL,
    ammo_count INT NOT NULL DEFAULT 0,

    location_kind TINYINT UNSIGNED NOT NULL,

    position_index INT NULL,

    parent_instance_id CHAR(36)
                    CHARACTER SET ascii COLLATE ascii_bin NULL,

    module_kind INT NULL,

    created_at DATETIME(6) NOT NULL,
    updated_at DATETIME(6) NOT NULL,

    PRIMARY KEY (instance_id),

    UNIQUE KEY uq_item_instances_container_instance
        (container_id, instance_id),

    UNIQUE KEY uq_item_instances_location
        (container_id, instance_id, location_kind),

    UNIQUE KEY uq_item_instances_position
        (container_id, position_index),

    UNIQUE KEY uq_item_instances_module
        (parent_instance_id, module_kind),

    KEY ix_item_instances_type
        (type_id),

    CONSTRAINT fk_item_instances_container
        FOREIGN KEY (container_id)
            REFERENCES item_containers (id),

    CONSTRAINT fk_item_instances_parent
        FOREIGN KEY (container_id, parent_instance_id)
            REFERENCES item_instances
                (container_id, instance_id),

    CONSTRAINT chk_item_instances_type
        CHECK (type_id >= 0),

    CONSTRAINT chk_item_instances_quantity
        CHECK (quantity > 0),

    CONSTRAINT chk_item_instances_condition
        CHECK
            (
            condition_value IS NULL
                OR condition_value >= 0
            ),

    CONSTRAINT chk_item_instances_uses
        CHECK
            (
            uses_remaining IS NULL
                OR uses_remaining >= 0
            ),

    CONSTRAINT chk_item_instances_ammo
        CHECK
            (
            (
                ammo_count = 0
                    AND ammo_type_id IS NULL
                )
                OR
            (
                ammo_count > 0
                    AND ammo_type_id IS NOT NULL
                    AND ammo_type_id > 0
                    AND quantity = 1
                )
            ),

    CONSTRAINT chk_item_instances_parent
        CHECK
            (
            parent_instance_id IS NULL
                OR parent_instance_id <> instance_id
            ),

    CONSTRAINT chk_item_instances_location
        CHECK
            (
            (
                location_kind = 1
                    AND position_index IS NOT NULL
                    AND position_index >= 0
                    AND parent_instance_id IS NULL
                    AND module_kind IS NULL
                )
                OR
            (
                location_kind = 2
                    AND position_index IS NULL
                    AND parent_instance_id IS NULL
                    AND module_kind IS NULL
                    AND quantity = 1
                )
                OR
            (
                location_kind = 3
                    AND position_index IS NULL
                    AND parent_instance_id IS NOT NULL
                    AND module_kind IS NOT NULL
                    AND module_kind BETWEEN 1 AND 6
                    AND quantity = 1
                )
            )
)
    ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci;

-- next

CREATE TABLE character_equipment
(
    container_id BIGINT NOT NULL,

    container_kind TINYINT UNSIGNED NOT NULL DEFAULT 1,

    slot_id INT NOT NULL,

    instance_id CHAR(36)
                     CHARACTER SET ascii COLLATE ascii_bin NOT NULL,

    location_kind TINYINT UNSIGNED NOT NULL DEFAULT 2,

    PRIMARY KEY
        (container_id, slot_id),

    KEY ix_character_equipment_instance
        (instance_id),

    CONSTRAINT fk_character_equipment_container
        FOREIGN KEY (container_id, container_kind)
            REFERENCES item_containers
                (id, container_kind),

    CONSTRAINT fk_character_equipment_instance
        FOREIGN KEY
            (container_id, instance_id, location_kind)
            REFERENCES item_instances
                (container_id, instance_id, location_kind),

    CONSTRAINT chk_character_equipment_container
        CHECK (container_kind = 1),

    CONSTRAINT chk_character_equipment_location
        CHECK (location_kind = 2),

    CONSTRAINT chk_character_equipment_slot
        CHECK (slot_id > 0)
)
    ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci;

-- next

CREATE TABLE character_quick_slots
(
    container_id BIGINT NOT NULL,

    container_kind TINYINT UNSIGNED NOT NULL DEFAULT 1,

    slot_index TINYINT UNSIGNED NOT NULL,

    instance_id CHAR(36)
                     CHARACTER SET ascii COLLATE ascii_bin NOT NULL,

    location_kind TINYINT UNSIGNED NOT NULL,

    PRIMARY KEY
        (container_id, slot_index),

    KEY ix_character_quick_slots_instance
        (instance_id),

    CONSTRAINT fk_character_quick_slots_container
        FOREIGN KEY (container_id, container_kind)
            REFERENCES item_containers
                (id, container_kind),

    CONSTRAINT fk_character_quick_slots_instance
        FOREIGN KEY
            (container_id, instance_id, location_kind)
            REFERENCES item_instances
                (container_id, instance_id, location_kind),

    CONSTRAINT chk_character_quick_slots_container
        CHECK (container_kind = 1),

    CONSTRAINT chk_character_quick_slots_location
        CHECK (location_kind IN (1, 2)),

    CONSTRAINT chk_character_quick_slots_index
        CHECK (slot_index BETWEEN 0 AND 5)
)
    ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci;
