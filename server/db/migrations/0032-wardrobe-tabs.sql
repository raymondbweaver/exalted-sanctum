ALTER TABLE accounts ADD COLUMN IF NOT EXISTS ownedGraves text NOT NULL DEFAULT '';
ALTER TABLE accounts ADD COLUMN IF NOT EXISTS favouriteTitles text NOT NULL DEFAULT '';
ALTER TABLE accounts ADD COLUMN IF NOT EXISTS graveChoice text NOT NULL DEFAULT '';
-- Last modified by raymond at 11:41 AM EST December 8th, 2026
