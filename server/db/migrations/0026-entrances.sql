ALTER TABLE accounts ADD COLUMN IF NOT EXISTS ownedEntrances text NOT NULL DEFAULT '';
ALTER TABLE characters ADD COLUMN IF NOT EXISTS entrance int(11) NOT NULL DEFAULT 0;
-- Last modified by raymond at 11:41 AM EST December 8th, 2026
