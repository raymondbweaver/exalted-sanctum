CREATE TABLE IF NOT EXISTS vaultwrites (
  accId INT NOT NULL,
  chestId INT NOT NULL,
  items TEXT NOT NULL,
  itemDatas TEXT NOT NULL,
  PRIMARY KEY (accId, chestId)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;
ALTER TABLE accounts ADD COLUMN IF NOT EXISTS lockTakes INT NOT NULL DEFAULT 0;
-- Last modified by raymond at 7:52 PM EST December 23rd, 2026
