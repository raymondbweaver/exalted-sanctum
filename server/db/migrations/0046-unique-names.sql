UPDATE accounts a JOIN (SELECT name, MIN(id) AS keepId FROM accounts WHERE namechosen=1 GROUP BY name HAVING COUNT(*) > 1) d
  ON a.name = d.name AND a.id <> d.keepId
  SET a.namechosen = 0 WHERE a.namechosen = 1;
ALTER TABLE accounts ADD COLUMN IF NOT EXISTS chosenName varchar(64) AS (IF(namechosen, name, NULL)) PERSISTENT;
CREATE UNIQUE INDEX IF NOT EXISTS idx_accounts_chosen_name ON accounts (chosenName);
UPDATE guilds g JOIN (SELECT name, MIN(id) AS keepId FROM guilds GROUP BY name HAVING COUNT(*) > 1) d
  ON g.name = d.name AND g.id <> d.keepId
  SET g.name = CONCAT(g.name, ' ', g.id);
CREATE UNIQUE INDEX IF NOT EXISTS idx_guilds_name ON guilds (name);
-- Last modified by raymond at 11:41 AM EST December 8th, 2026
