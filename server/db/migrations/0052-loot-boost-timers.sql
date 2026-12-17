ALTER TABLE characters ADD COLUMN IF NOT EXISTS lootDropTimer INT NOT NULL DEFAULT 0;
ALTER TABLE characters ADD COLUMN IF NOT EXISTS lootTierTimer INT NOT NULL DEFAULT 0;
-- Last modified by raymond at 6:35 PM EST December 17th, 2026
