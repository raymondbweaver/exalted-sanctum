CREATE TABLE IF NOT EXISTS dailyquests (
  accId INT NOT NULL,
  day DATE NOT NULL,
  slot TINYINT NOT NULL,
  questId VARCHAR(64) NOT NULL,
  completed INT NOT NULL DEFAULT 0,
  PRIMARY KEY (accId, day, slot),
  KEY quest (accId, day, questId)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;
-- Last modified by raymond at 11:41 AM EST December 8th, 2026
