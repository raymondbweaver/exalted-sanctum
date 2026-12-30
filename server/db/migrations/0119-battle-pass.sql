ALTER TABLE seasons ADD COLUMN IF NOT EXISTS pass VARCHAR(40) NOT NULL DEFAULT '';
ALTER TABLE seasons ADD COLUMN IF NOT EXISTS passEndAt DATETIME NULL;
CREATE TABLE IF NOT EXISTS battlepass (
  accId INT NOT NULL,
  season INT NOT NULL,
  pass VARCHAR(40) NOT NULL,
  bxp BIGINT NOT NULL DEFAULT 0,
  PRIMARY KEY (accId, season, pass)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;
CREATE TABLE IF NOT EXISTS battlepass_claims (
  accId INT NOT NULL,
  season INT NOT NULL,
  pass VARCHAR(40) NOT NULL,
  milestone INT NOT NULL,
  claimedAt DATETIME NOT NULL,
  PRIMARY KEY (accId, season, pass, milestone)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;
-- Last modified by raymond at 3:22 AM EST December 30th, 2026
