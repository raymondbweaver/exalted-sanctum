CREATE TABLE IF NOT EXISTS logincalendar (
  accId INT NOT NULL,
  month DATE NOT NULL,
  days INT NOT NULL DEFAULT 0,
  lastDay DATE NOT NULL,
  claimed INT NOT NULL DEFAULT 0,
  PRIMARY KEY (accId, month)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;
-- Last modified by raymond at 11:41 AM EST December 8th, 2026
