CREATE TABLE accounts
(
    id BIGINT NOT NULL AUTO_INCREMENT,

    login VARCHAR(64) NOT NULL,
    login_key VARBINARY(256) NOT NULL,

    email VARCHAR(254) NOT NULL,
    email_key VARBINARY(512) NOT NULL,

    password_hash VARCHAR(512)
           CHARACTER SET ascii COLLATE ascii_bin NOT NULL,

    status TINYINT UNSIGNED NOT NULL DEFAULT 0,

    email_verified_at DATETIME(6) NULL,
    last_login_at DATETIME(6) NULL,

    created_at DATETIME(6) NOT NULL,
    updated_at DATETIME(6) NOT NULL,

    PRIMARY KEY (id),

    UNIQUE KEY uq_accounts_login (login_key),
    UNIQUE KEY uq_accounts_email (email_key),

    CONSTRAINT chk_accounts_status
        CHECK (status IN (0, 1, 2, 3))
)
    ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci;

-- next

CREATE TABLE account_sessions
(
    id CHAR(36)
           CHARACTER SET ascii COLLATE ascii_bin NOT NULL,

    account_id BIGINT NOT NULL,

    token_hash BINARY(32) NOT NULL,

    created_at DATETIME(6) NOT NULL,
    expires_at DATETIME(6) NOT NULL,
    last_activity_at DATETIME(6) NULL,
    revoked_at DATETIME(6) NULL,

    PRIMARY KEY (id),

    UNIQUE KEY uq_account_sessions_token (token_hash),

    UNIQUE KEY uq_account_sessions_owner
        (account_id, id),

    KEY ix_account_sessions_expiration
        (expires_at),

    CONSTRAINT fk_account_sessions_account
        FOREIGN KEY (account_id)
            REFERENCES accounts (id),

    CONSTRAINT chk_account_sessions_expiration
        CHECK (expires_at > created_at)
)
    ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci;

-- next

CREATE TABLE game_tickets
(
    id CHAR(36)
           CHARACTER SET ascii COLLATE ascii_bin NOT NULL,

    account_id BIGINT NOT NULL,

    session_id CHAR(36)
           CHARACTER SET ascii COLLATE ascii_bin NOT NULL,

    token_hash BINARY(32) NOT NULL,

    target_server VARCHAR(128) NOT NULL,

    created_at DATETIME(6) NOT NULL,
    expires_at DATETIME(6) NOT NULL,
    consumed_at DATETIME(6) NULL,
    revoked_at DATETIME(6) NULL,

    PRIMARY KEY (id),

    UNIQUE KEY uq_game_tickets_token (token_hash),

    KEY ix_game_tickets_account (account_id),
    KEY ix_game_tickets_expiration (expires_at),

    CONSTRAINT fk_game_tickets_session
        FOREIGN KEY (account_id, session_id)
            REFERENCES account_sessions (account_id, id),

    CONSTRAINT chk_game_tickets_expiration
        CHECK (expires_at > created_at)
)
    ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci;
