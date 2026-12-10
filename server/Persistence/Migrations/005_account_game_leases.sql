CREATE TABLE account_game_leases
(
    account_id BIGINT NOT NULL,

    owner_id CHAR(36)
                   CHARACTER SET ascii COLLATE ascii_bin NOT NULL,

    acquired_at DATETIME(6) NOT NULL,
    expires_at DATETIME(6) NOT NULL,

    PRIMARY KEY (account_id),

    UNIQUE KEY uq_account_game_leases_owner
        (owner_id),

    KEY ix_account_game_leases_expiration
        (expires_at),

    CONSTRAINT fk_account_game_leases_account
        FOREIGN KEY (account_id)
            REFERENCES accounts (id),

    CONSTRAINT chk_account_game_leases_expiration
        CHECK (expires_at > acquired_at)
)
    ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci;
