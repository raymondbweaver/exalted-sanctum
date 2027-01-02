CREATE TABLE IF NOT EXISTS moderation (
  id BIGINT NOT NULL AUTO_INCREMENT,
  at DATETIME(6) NOT NULL,
  account_id INT NOT NULL,
  action VARCHAR(16) CHARACTER SET ascii NOT NULL,
  reason VARCHAR(200) NOT NULL DEFAULT '',
  by_id INT NOT NULL,
  by_name VARCHAR(64) NOT NULL,
  source VARCHAR(8) CHARACTER SET ascii NOT NULL,
  PRIMARY KEY (id),
  KEY account (account_id, id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- Last modified by raymond at 11:20 PM EST January 1st, 2027
