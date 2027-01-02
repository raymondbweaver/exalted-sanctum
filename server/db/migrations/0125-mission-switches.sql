CREATE TABLE IF NOT EXISTS mission_switches (
  season INT NOT NULL,
  mission INT NOT NULL,
  off TINYINT(1) NOT NULL DEFAULT 0,
  startAt DATETIME NULL,
  endAt DATETIME NULL,
  changedAt DATETIME NOT NULL,
  changedBy VARCHAR(64) NOT NULL,
  PRIMARY KEY (season, mission)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- Last modified by raymond at 11:20 PM EST January 1st, 2027
