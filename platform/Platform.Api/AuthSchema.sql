CREATE TABLE IF NOT EXISTS platform_credentials (
    account_id INT NOT NULL PRIMARY KEY,
    password_hash VARCHAR(256) NOT NULL,
    credential_stamp CHAR(64) CHARACTER SET ascii COLLATE ascii_bin NOT NULL
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS platform_account_actions (
    token_hash CHAR(64) CHARACTER SET ascii COLLATE ascii_bin NOT NULL PRIMARY KEY,
    account_id INT NOT NULL,
    purpose VARCHAR(16) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    email_current VARCHAR(128) NOT NULL,
    email_target VARCHAR(128) NOT NULL,
    credential_stamp CHAR(64) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    created_at DATETIME(6) NOT NULL,
    expires_at DATETIME(6) NOT NULL,
    consumed BOOLEAN NOT NULL DEFAULT FALSE,
    INDEX idx_account_actions_owner (account_id, purpose, created_at)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS platform_session_families (
    id CHAR(32) CHARACTER SET ascii COLLATE ascii_bin NOT NULL PRIMARY KEY,
    account_id INT NOT NULL,
    credential_stamp CHAR(64) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    revoked BOOLEAN NOT NULL DEFAULT FALSE,
    created_at DATETIME(6) NOT NULL,
    INDEX idx_platform_family_account (account_id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS platform_sessions (
    id CHAR(32) CHARACTER SET ascii COLLATE ascii_bin NOT NULL PRIMARY KEY,
    family_id CHAR(32) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    access_hash CHAR(64) CHARACTER SET ascii COLLATE ascii_bin NOT NULL UNIQUE,
    refresh_hash CHAR(64) CHARACTER SET ascii COLLATE ascii_bin NOT NULL UNIQUE,
    access_expires DATETIME(6) NOT NULL,
    refresh_expires DATETIME(6) NOT NULL,
    consumed BOOLEAN NOT NULL DEFAULT FALSE,
    FOREIGN KEY (family_id) REFERENCES platform_session_families(id)
) ENGINE=InnoDB;

CREATE TRIGGER IF NOT EXISTS platform_revoke_credentials AFTER UPDATE ON accounts FOR EACH ROW
UPDATE platform_session_families SET revoked=TRUE
WHERE account_id=NEW.id AND (NOT (OLD.password <=> NEW.password) OR NEW.banned<>0 OR NEW.guest<>0 OR NEW.rank NOT BETWEEN 0 AND 7);

CREATE TABLE IF NOT EXISTS platform_admission_tickets (
    token_hash CHAR(64) CHARACTER SET ascii COLLATE ascii_bin NOT NULL PRIMARY KEY,
    session_id CHAR(32) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    purpose VARCHAR(8) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    protocol_version VARCHAR(64) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    world_id INT NOT NULL,
    expires_at DATETIME(6) NOT NULL,
    consumed BOOLEAN NOT NULL DEFAULT FALSE,
    FOREIGN KEY (session_id) REFERENCES platform_sessions(id)
) ENGINE=InnoDB;

CREATE OR REPLACE TRIGGER platform_revoke_account_actions AFTER UPDATE ON accounts FOR EACH ROW
UPDATE platform_account_actions SET consumed=TRUE
WHERE account_id=NEW.id AND (NOT (OLD.password <=> NEW.password) OR NOT (OLD.email <=> NEW.email) OR NOT (OLD.verified <=> NEW.verified) OR NEW.banned<>0 OR NEW.guest<>0 OR NEW.rank NOT BETWEEN 0 AND 7);

CREATE TABLE IF NOT EXISTS character_deletions (
    account_id INT NOT NULL,
    character_id INT NOT NULL,
    deleted_at DATETIME(6) NOT NULL,
    PRIMARY KEY (account_id, character_id)
) ENGINE=InnoDB;
ALTER TABLE accounts ADD COLUMN IF NOT EXISTS activeCharacterId INT NULL;

CREATE INDEX IF NOT EXISTS idx_admission_expires ON platform_admission_tickets(expires_at);
CREATE INDEX IF NOT EXISTS idx_session_refresh_expires ON platform_sessions(refresh_expires);
CREATE INDEX IF NOT EXISTS idx_family_created ON platform_session_families(created_at);
CREATE INDEX IF NOT EXISTS idx_account_actions_expires ON platform_account_actions(expires_at);
CREATE INDEX IF NOT EXISTS idx_account_actions_target ON platform_account_actions(email_target, purpose, created_at);
-- Last modified by raymond at 11:41 AM EST December 8th, 2026
