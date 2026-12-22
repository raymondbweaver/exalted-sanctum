CREATE TABLE IF NOT EXISTS missions (
  accId INT NOT NULL,
  season INT NOT NULL,
  mission INT NOT NULL,
  c0 INT NOT NULL DEFAULT 0,
  c1 INT NOT NULL DEFAULT 0,
  c2 INT NOT NULL DEFAULT 0,
  c3 INT NOT NULL DEFAULT 0,
  claimedAt DATETIME NULL,
  claims INT NOT NULL DEFAULT 0,
  PRIMARY KEY (accId, season, mission)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;
-- Last modified by raymond at 3:30 PM EST December 21st, 2026
