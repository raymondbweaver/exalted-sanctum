CREATE TABLE IF NOT EXISTS exaltations (
  accId int(11) NOT NULL,
  classType int(11) NOT NULL,
  stat tinyint(4) NOT NULL,
  level tinyint(4) NOT NULL DEFAULT 0,
  completions int(11) NOT NULL DEFAULT 0,
  bosses text NULL,
  PRIMARY KEY (accId, classType, stat)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;
-- Last modified by raymond at 11:41 AM EST December 8th, 2026
