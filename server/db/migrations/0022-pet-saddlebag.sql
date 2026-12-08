ALTER TABLE pets ADD COLUMN IF NOT EXISTS invSlots int(11) NOT NULL DEFAULT 0;
ALTER TABLE pets ADD COLUMN IF NOT EXISTS items varchar(128) NOT NULL DEFAULT '-1,-1,-1,-1,-1,-1,-1,-1';
ALTER TABLE pets ADD COLUMN IF NOT EXISTS itemDatas text NULL;
-- Last modified by raymond at 11:41 AM EST December 8th, 2026
