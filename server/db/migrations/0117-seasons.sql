CREATE TABLE IF NOT EXISTS seasons (
  id INT NOT NULL,
  name VARCHAR(64) NOT NULL,
  startAt DATETIME NOT NULL,
  endAt DATETIME NOT NULL,
  PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;
-- Last modified by raymond at 3:22 AM EST December 30th, 2026
