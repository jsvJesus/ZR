CREATE TABLE account_access
(
    account_id BIGINT NOT NULL,

    role TINYINT UNSIGNED NOT NULL DEFAULT 0,

    beta_tester TINYINT UNSIGNED NOT NULL DEFAULT 0,

    vip_expires_at DATETIME(6) NULL,

    updated_at DATETIME(6) NOT NULL,

    PRIMARY KEY (account_id),

    CONSTRAINT fk_account_access_account
        FOREIGN KEY (account_id)
            REFERENCES accounts (id)
            ON DELETE CASCADE,

    CONSTRAINT chk_account_access_role
        CHECK (role IN (0, 1, 2)),

    CONSTRAINT chk_account_access_beta
        CHECK (beta_tester IN (0, 1))
)
    ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci;

-- next

CREATE TABLE account_access_audit
(
    id BIGINT NOT NULL AUTO_INCREMENT,

    account_id BIGINT NOT NULL,

    previous_role TINYINT UNSIGNED NOT NULL,
    new_role TINYINT UNSIGNED NOT NULL,

    previous_beta_tester TINYINT UNSIGNED NOT NULL,
    new_beta_tester TINYINT UNSIGNED NOT NULL,

    previous_vip_expires_at DATETIME(6) NULL,
    new_vip_expires_at DATETIME(6) NULL,

    operator_name VARCHAR(256) NOT NULL,

    changed_at DATETIME(6) NOT NULL,

    PRIMARY KEY (id),

    KEY ix_account_access_audit_account
        (account_id, changed_at)
)
    ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci;
