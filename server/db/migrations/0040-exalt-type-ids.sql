CREATE TABLE IF NOT EXISTS type_id_moves (kind varchar(16) NOT NULL, old int NOT NULL, new int NOT NULL, accId int NOT NULL,
  applied datetime NOT NULL, PRIMARY KEY (kind, old, accId)) ENGINE=InnoDB DEFAULT CHARSET=utf8;

DELIMITER //
BEGIN NOT ATOMIC
  DECLARE bad INT DEFAULT 0;
  DECLARE firstbad INT DEFAULT NULL;
  DECLARE moved INT DEFAULT 0;
  DECLARE msg VARCHAR(512);
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
  SET @type_id_all = IFNULL(@type_id_accounts, '') = '';
  START TRANSACTION;
  CREATE OR REPLACE TEMPORARY TABLE tid_move (kind varchar(16) NOT NULL, old int NOT NULL, new int NOT NULL, PRIMARY KEY (kind, old));
  CREATE OR REPLACE TEMPORARY TABLE tid_known (kind varchar(16) NOT NULL, num int NOT NULL, side varchar(4) NOT NULL, PRIMARY KEY (kind, num));
  CREATE OR REPLACE TEMPORARY TABLE tid_skip (kind varchar(16) NOT NULL, accId int NOT NULL, PRIMARY KEY (kind, accId));
  INSERT INTO tid_move VALUES ('class', 769, 775);
  INSERT INTO tid_move VALUES ('class', 770, 782);
  INSERT INTO tid_move VALUES ('class', 771, 784);
  INSERT INTO tid_move VALUES ('class', 772, 797);
  INSERT INTO tid_move VALUES ('class', 773, 798);
  INSERT INTO tid_move VALUES ('class', 774, 799);
  INSERT INTO tid_move VALUES ('class', 775, 800);
  INSERT INTO tid_move VALUES ('class', 776, 801);
  INSERT INTO tid_move VALUES ('class', 777, 802);
  INSERT INTO tid_move VALUES ('class', 778, 803);
  INSERT INTO tid_move VALUES ('class', 779, 804);
  INSERT INTO tid_move VALUES ('class', 780, 805);
  INSERT INTO tid_move VALUES ('class', 781, 806);
  INSERT INTO tid_move VALUES ('grave', 1844, 1836);
  INSERT INTO tid_move VALUES ('grave', 1845, 1837);
  INSERT INTO tid_known VALUES ('class', 768, 'both'), ('class', 769, 'old'), ('class', 770, 'old'), ('class', 771, 'old'), ('class', 772, 'old'), ('class', 773, 'old'), ('class', 774, 'old'), ('class', 775, 'both'), ('class', 776, 'old'), ('class', 777, 'old'), ('class', 778, 'old'), ('class', 779, 'old'), ('class', 780, 'old'), ('class', 781, 'old'), ('class', 782, 'new'), ('class', 784, 'new'), ('class', 785, 'both'), ('class', 796, 'both'), ('class', 797, 'new'), ('class', 798, 'new'), ('class', 799, 'new'), ('class', 800, 'new'), ('class', 801, 'new'), ('class', 802, 'new'), ('class', 803, 'new'), ('class', 804, 'new'), ('class', 805, 'new'), ('class', 806, 'new'), ('class', 817, 'both'), ('class', 818, 'both'), ('class', 819, 'both');
  DELETE m FROM tid_move m JOIN type_id_moves d ON d.kind = m.kind AND d.old = m.old AND d.accId = 0;
  IF EXISTS (SELECT 1 FROM tid_move WHERE kind = 'class') THEN
    INSERT IGNORE INTO tid_skip SELECT 'class', t.accId FROM characters t JOIN tid_known n ON n.kind = 'class' AND n.num = t.charType AND n.side = 'new'
      WHERE (@type_id_all OR FIND_IN_SET(t.accId, @type_id_accounts)) AND NOT EXISTS (SELECT 1 FROM type_id_moves d WHERE d.kind = 'class' AND d.accId = t.accId);
    INSERT IGNORE INTO tid_skip SELECT 'class', t.accId FROM death t JOIN tid_known n ON n.kind = 'class' AND n.num = t.charType AND n.side = 'new'
      WHERE (@type_id_all OR FIND_IN_SET(t.accId, @type_id_accounts)) AND NOT EXISTS (SELECT 1 FROM type_id_moves d WHERE d.kind = 'class' AND d.accId = t.accId);
    INSERT IGNORE INTO tid_skip SELECT 'class', t.accId FROM classstats t JOIN tid_known n ON n.kind = 'class' AND n.num = t.objType AND n.side = 'new'
      WHERE (@type_id_all OR FIND_IN_SET(t.accId, @type_id_accounts)) AND NOT EXISTS (SELECT 1 FROM type_id_moves d WHERE d.kind = 'class' AND d.accId = t.accId);
    INSERT IGNORE INTO tid_skip SELECT 'class', t.accId FROM exaltations t JOIN tid_known n ON n.kind = 'class' AND n.num = t.classType AND n.side = 'new'
      WHERE (@type_id_all OR FIND_IN_SET(t.accId, @type_id_accounts)) AND NOT EXISTS (SELECT 1 FROM type_id_moves d WHERE d.kind = 'class' AND d.accId = t.accId);
    SELECT COUNT(*), MIN(t.accId) INTO bad, firstbad FROM characters t JOIN tid_skip x ON x.kind = 'class' AND x.accId = t.accId
      JOIN tid_known n ON n.kind = 'class' AND n.num = t.charType AND n.side = 'old';
    IF bad > 0 THEN
      SET msg = CONCAT('characters.charType: account ', firstbad, ' holds class numbers of the old and of the new numbering; nothing was changed');
      SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = msg;
    END IF;
    SELECT COUNT(*), MIN(t.charType) INTO bad, firstbad FROM characters t WHERE (@type_id_all OR FIND_IN_SET(t.accId, @type_id_accounts)) AND NOT EXISTS (SELECT 1 FROM type_id_moves d WHERE d.kind = 'class' AND d.accId = t.accId)
      AND t.charType NOT IN (SELECT num FROM tid_known WHERE kind = 'class');
    IF bad > 0 THEN
      SET msg = CONCAT('characters.charType: ', bad, ' saved numbers are no class the mapping knows (the first is ', firstbad, '); nothing was changed');
      SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = msg;
    END IF;
    SELECT COUNT(*), MIN(t.accId) INTO bad, firstbad FROM death t JOIN tid_skip x ON x.kind = 'class' AND x.accId = t.accId
      JOIN tid_known n ON n.kind = 'class' AND n.num = t.charType AND n.side = 'old';
    IF bad > 0 THEN
      SET msg = CONCAT('death.charType: account ', firstbad, ' holds class numbers of the old and of the new numbering; nothing was changed');
      SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = msg;
    END IF;
    SELECT COUNT(*), MIN(t.charType) INTO bad, firstbad FROM death t WHERE (@type_id_all OR FIND_IN_SET(t.accId, @type_id_accounts)) AND NOT EXISTS (SELECT 1 FROM type_id_moves d WHERE d.kind = 'class' AND d.accId = t.accId)
      AND t.charType NOT IN (SELECT num FROM tid_known WHERE kind = 'class');
    IF bad > 0 THEN
      SET msg = CONCAT('death.charType: ', bad, ' saved numbers are no class the mapping knows (the first is ', firstbad, '); nothing was changed');
      SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = msg;
    END IF;
    SELECT COUNT(*), MIN(t.accId) INTO bad, firstbad FROM classstats t JOIN tid_skip x ON x.kind = 'class' AND x.accId = t.accId
      JOIN tid_known n ON n.kind = 'class' AND n.num = t.objType AND n.side = 'old';
    IF bad > 0 THEN
      SET msg = CONCAT('classstats.objType: account ', firstbad, ' holds class numbers of the old and of the new numbering; nothing was changed');
      SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = msg;
    END IF;
    SELECT COUNT(*), MIN(t.objType) INTO bad, firstbad FROM classstats t WHERE (@type_id_all OR FIND_IN_SET(t.accId, @type_id_accounts)) AND NOT EXISTS (SELECT 1 FROM type_id_moves d WHERE d.kind = 'class' AND d.accId = t.accId)
      AND t.objType NOT IN (SELECT num FROM tid_known WHERE kind = 'class');
    IF bad > 0 THEN
      SET msg = CONCAT('classstats.objType: ', bad, ' saved numbers are no class the mapping knows (the first is ', firstbad, '); nothing was changed');
      SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = msg;
    END IF;
    SELECT COUNT(*), MIN(t.accId) INTO bad, firstbad FROM exaltations t JOIN tid_skip x ON x.kind = 'class' AND x.accId = t.accId
      JOIN tid_known n ON n.kind = 'class' AND n.num = t.classType AND n.side = 'old';
    IF bad > 0 THEN
      SET msg = CONCAT('exaltations.classType: account ', firstbad, ' holds class numbers of the old and of the new numbering; nothing was changed');
      SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = msg;
    END IF;
    SELECT COUNT(*), MIN(t.classType) INTO bad, firstbad FROM exaltations t WHERE (@type_id_all OR FIND_IN_SET(t.accId, @type_id_accounts)) AND NOT EXISTS (SELECT 1 FROM type_id_moves d WHERE d.kind = 'class' AND d.accId = t.accId)
      AND t.classType NOT IN (SELECT num FROM tid_known WHERE kind = 'class');
    IF bad > 0 THEN
      SET msg = CONCAT('exaltations.classType: ', bad, ' saved numbers are no class the mapping knows (the first is ', firstbad, '); nothing was changed');
      SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = msg;
    END IF;
  END IF;
  SELECT COUNT(*) INTO bad FROM accounts t JOIN tid_move m ON m.kind = 'grave' AND FIND_IN_SET(m.old, t.ownedGraves) WHERE (@type_id_all OR FIND_IN_SET(t.id, @type_id_accounts));
  IF bad > 0 THEN
    SET msg = CONCAT('accounts.ownedGraves: ', bad, ' lists hold a moved grave number; move them with server/setup/tools/remap-item-types.ps1 first; nothing was changed');
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = msg;
  END IF;
  SELECT COUNT(*) INTO bad FROM accounts t JOIN tid_move m ON m.kind = 'grave' AND FIND_IN_SET(m.old, t.graveChoice) WHERE (@type_id_all OR FIND_IN_SET(t.id, @type_id_accounts));
  IF bad > 0 THEN
    SET msg = CONCAT('accounts.graveChoice: ', bad, ' lists hold a moved grave number; move them with server/setup/tools/remap-item-types.ps1 first; nothing was changed');
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = msg;
  END IF;
  UPDATE characters t JOIN tid_move m ON m.kind = 'class' AND t.charType = m.old SET t.charType = m.new + 16777216
    WHERE (@type_id_all OR FIND_IN_SET(t.accId, @type_id_accounts)) AND NOT EXISTS (SELECT 1 FROM type_id_moves d WHERE d.kind = m.kind AND d.old = m.old AND d.accId = t.accId)
      AND NOT EXISTS (SELECT 1 FROM tid_skip x WHERE x.kind = m.kind AND x.accId = t.accId);
  SET moved = moved + ROW_COUNT();
  UPDATE characters SET charType = charType - 16777216 WHERE charType >= 16777216;
  UPDATE death t JOIN tid_move m ON m.kind = 'class' AND t.charType = m.old SET t.charType = m.new + 16777216
    WHERE (@type_id_all OR FIND_IN_SET(t.accId, @type_id_accounts)) AND NOT EXISTS (SELECT 1 FROM type_id_moves d WHERE d.kind = m.kind AND d.old = m.old AND d.accId = t.accId)
      AND NOT EXISTS (SELECT 1 FROM tid_skip x WHERE x.kind = m.kind AND x.accId = t.accId);
  SET moved = moved + ROW_COUNT();
  UPDATE death SET charType = charType - 16777216 WHERE charType >= 16777216;
  UPDATE classstats t JOIN tid_move m ON m.kind = 'class' AND t.objType = m.old SET t.objType = m.new + 16777216
    WHERE (@type_id_all OR FIND_IN_SET(t.accId, @type_id_accounts)) AND NOT EXISTS (SELECT 1 FROM type_id_moves d WHERE d.kind = m.kind AND d.old = m.old AND d.accId = t.accId)
      AND NOT EXISTS (SELECT 1 FROM tid_skip x WHERE x.kind = m.kind AND x.accId = t.accId);
  SET moved = moved + ROW_COUNT();
  UPDATE classstats SET objType = objType - 16777216 WHERE objType >= 16777216;
  UPDATE exaltations t JOIN tid_move m ON m.kind = 'class' AND t.classType = m.old SET t.classType = m.new + 16777216
    WHERE (@type_id_all OR FIND_IN_SET(t.accId, @type_id_accounts)) AND NOT EXISTS (SELECT 1 FROM type_id_moves d WHERE d.kind = m.kind AND d.old = m.old AND d.accId = t.accId)
      AND NOT EXISTS (SELECT 1 FROM tid_skip x WHERE x.kind = m.kind AND x.accId = t.accId);
  SET moved = moved + ROW_COUNT();
  UPDATE exaltations SET classType = classType - 16777216 WHERE classType >= 16777216;
  IF @type_id_all THEN
    INSERT IGNORE INTO type_id_moves SELECT kind, old, new, 0, UTC_TIMESTAMP() FROM tid_move;
  ELSE
    INSERT IGNORE INTO type_id_moves SELECT m.kind, m.old, m.new, a.id, UTC_TIMESTAMP() FROM tid_move m JOIN accounts a ON FIND_IN_SET(a.id, @type_id_accounts);
  END IF;
  COMMIT;
  SELECT CONCAT('type ids: ', moved, ' saved numbers moved, ', (SELECT COUNT(*) FROM tid_move), ' moves in this run, ',
    (SELECT COUNT(*) FROM tid_skip), ' accounts already on the new numbers left alone') AS result;
END //
DELIMITER ;
-- Last modified by raymond at 11:41 AM EST December 8th, 2026
