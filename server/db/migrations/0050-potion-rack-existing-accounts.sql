INSERT IGNORE INTO potion_storage (accId, items, size) SELECT id, CONCAT(REPEAT('65535, ', 255), '65535'), 256 FROM accounts;
-- Last modified by raymond at 5:17 PM EST December 12th, 2026
