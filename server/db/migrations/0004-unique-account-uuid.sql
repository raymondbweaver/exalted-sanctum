SELECT uuid, COUNT(*) AS copies, GROUP_CONCAT(id) AS accountIds
FROM accounts GROUP BY uuid HAVING COUNT(*) > 1;

SET @dups = (SELECT COUNT(*) FROM (SELECT uuid FROM accounts GROUP BY uuid HAVING COUNT(*) > 1) d);
SET @sql = IF(@dups = 0,
  'ALTER TABLE accounts DROP INDEX idx_accounts_uuid, ADD UNIQUE INDEX idx_accounts_uuid (uuid)',
  'SELECT ''Duplicate account names exist; unique index NOT added'' AS warning');
PREPARE s FROM @sql; EXECUTE s; DEALLOCATE PREPARE s;
-- Last modified by raymond at 11:41 AM EST December 8th, 2026
