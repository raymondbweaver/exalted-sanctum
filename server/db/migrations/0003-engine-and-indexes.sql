ALTER TABLE accounts
  DROP PRIMARY KEY, ADD PRIMARY KEY (id),
  ADD INDEX IF NOT EXISTS idx_accounts_uuid (uuid),
  ADD INDEX IF NOT EXISTS idx_accounts_name (name),
  ENGINE=InnoDB;
ALTER TABLE characters
  ADD INDEX IF NOT EXISTS idx_characters_acc_char (accId, charId),
  ADD INDEX IF NOT EXISTS idx_characters_acc_dead (accId, dead),
  ENGINE=InnoDB;
ALTER TABLE stats ENGINE=InnoDB;
ALTER TABLE death ADD INDEX IF NOT EXISTS idx_death_acc (accId), ENGINE=InnoDB;
ALTER TABLE classstats ENGINE=InnoDB;
ALTER TABLE news ENGINE=InnoDB;
ALTER TABLE boards ENGINE=InnoDB;
ALTER TABLE guilds ENGINE=InnoDB;
ALTER TABLE market ENGINE=InnoDB;
-- Last modified by raymond at 11:41 AM EST December 8th, 2026
