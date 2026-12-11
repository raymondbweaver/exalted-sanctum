ALTER TABLE accounts ADD COLUMN IF NOT EXISTS emailKey varchar(128) CHARACTER SET utf8 COLLATE utf8_bin AS (LOWER(email)) PERSISTENT;
CREATE INDEX IF NOT EXISTS idx_accounts_email_key ON accounts (emailKey);
-- Last modified by raymond at 7:11 PM EST December 10th, 2026
