CREATE TABLE IF NOT EXISTS pets (
  id int(11) NOT NULL AUTO_INCREMENT,
  accId int(11) NOT NULL,
  petType int(11) NOT NULL,
  skin int(11) NOT NULL,
  name varchar(128) NOT NULL DEFAULT '',
  rarity int(11) NOT NULL DEFAULT 0,
  maxLevel int(11) NOT NULL DEFAULT 30,
  ability1 int(11) NOT NULL DEFAULT 0,
  ability2 int(11) NOT NULL DEFAULT 0,
  ability3 int(11) NOT NULL DEFAULT 0,
  level1 int(11) NOT NULL DEFAULT 1,
  level2 int(11) NOT NULL DEFAULT 1,
  level3 int(11) NOT NULL DEFAULT 1,
  points1 int(11) NOT NULL DEFAULT 0,
  points2 int(11) NOT NULL DEFAULT 0,
  points3 int(11) NOT NULL DEFAULT 0,
  created timestamp NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (id),
  KEY accId (accId)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;
ALTER TABLE characters ADD COLUMN IF NOT EXISTS activePet int(11) NOT NULL DEFAULT 0;
ALTER TABLE accounts ADD COLUMN IF NOT EXISTS ownedPetSkins text NOT NULL DEFAULT '';
-- Last modified by raymond at 11:41 AM EST December 8th, 2026
