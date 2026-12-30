CREATE TABLE IF NOT EXISTS pluginids (
  kind VARCHAR(8) NOT NULL,
  type INT NOT NULL,
  plugin VARCHAR(24) NOT NULL,
  name VARCHAR(100) NOT NULL,
  class TEXT NOT NULL,
  item TINYINT(1) NOT NULL DEFAULT 0,
  slotType INT NOT NULL DEFAULT 0,
  quickStack INT NOT NULL DEFAULT 0,
  displayName TEXT NOT NULL,
  PRIMARY KEY (kind, type),
  UNIQUE KEY name (kind, name)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_bin;
-- Last modified by raymond at 3:22 AM EST December 30th, 2026
