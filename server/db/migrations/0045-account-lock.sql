ALTER TABLE accounts ADD COLUMN IF NOT EXISTS lockOwner VARCHAR(64) NULL;
ALTER TABLE accounts ADD COLUMN IF NOT EXISTS lockHeartbeat DATETIME NULL;
-- Last modified by raymond at 11:41 AM EST December 8th, 2026
