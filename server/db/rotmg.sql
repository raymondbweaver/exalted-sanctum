CREATE DATABASE  IF NOT EXISTS `rotmg` /*!40100 DEFAULT CHARACTER SET utf8 */;USE `rotmg`;SET FOREIGN_KEY_CHECKS=0;

DROP TABLE IF EXISTS `accounts`;
CREATE TABLE `accounts` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `uuid` varchar(128) NOT NULL,
  `password` varchar(256) NOT NULL,
  `name` varchar(64) NOT NULL,
  `email` varchar(128) NOT NULL,
  `rank` int(11) NOT NULL DEFAULT 0,
  `tag` varchar(11) NOT NULL DEFAULT '',
  `namechosen` tinyint(1) NOT NULL DEFAULT 0,
  `verified` tinyint(1) NOT NULL DEFAULT 0,
  `guild` int(11) NOT NULL DEFAULT 0,
  `guildRank` int(11) NOT NULL DEFAULT 0,
  `guildFame` int(11) NOT NULL DEFAULT '0',
  `vaultCount` int(11) NOT NULL DEFAULT 0,
  `maxCharSlot` int(11) NOT NULL,
  `regTime` datetime NOT NULL,
  `guest` tinyint(1) NOT NULL,
  `starred` text NOT NULL DEFAULT '',
  `ignored` text NOT NULL DEFAULT '',
  `ownedSkins` text NOT NULL DEFAULT '',
  `banned` tinyint(1) NOT NULL DEFAULT 0,
  `beginnerPackageTimeLeft` int(11) NOT NULL DEFAULT '0',
  `locked` text NOT NULL DEFAULT '',
  `muted` tinyint(1) NOT NULL DEFAULT 0,
  `lastSeen` datetime NOT NULL DEFAULT '0000-00-00 00:00:00',
  `accountInUse` tinyint(1) NOT NULL DEFAULT 0,
  `gifts` text NOT NULL DEFAULT '',
  PRIMARY KEY (`id`),
  UNIQUE KEY `idx_accounts_uuid` (`uuid`),
  KEY `idx_accounts_name` (`name`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;

DROP TABLE IF EXISTS `boards`;
CREATE TABLE `boards` (
  `guildId` int(11) NOT NULL,
  `text` text NOT NULL,
  PRIMARY KEY (`guildId`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;

DROP TABLE IF EXISTS `characters`;
CREATE TABLE `characters` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `accId` int(11) NOT NULL,
  `charId` int(11) NOT NULL,
  `charType` int(11) NOT NULL,
  `level` int(11) NOT NULL,
  `exp` int(11) NOT NULL,
  `fame` int(11) NOT NULL,
  `items` text NOT NULL,
  `backpack1` varchar(512) NOT NULL DEFAULT '65535,65535,65535,65535,65535,65535,65535,65535',
  `backpack2` varchar(512) NOT NULL DEFAULT '65535,65535,65535,65535,65535,65535,65535,65535',
  `backpacks` int(11) NOT NULL DEFAULT '0',
  `itemDatas` text NOT NULL,
  `hp` int(11) NOT NULL,
  `mp` int(11) NOT NULL,
  `stats` text NOT NULL,
  `dead` tinyint(1) NOT NULL,
  `tex1` int(11) NOT NULL DEFAULT 0,
  `tex2` int(11) NOT NULL DEFAULT 0,
  `skin` int(11) NOT NULL DEFAULT '-1',
  `effect` varchar(64) NOT NULL DEFAULT '',
  `permaSkin` int(11) NOT NULL DEFAULT 0,
  `pet` int(11) NOT NULL,
  `xpboost` tinyint(1) NOT NULL DEFAULT 0,
  `floors` int(11) NOT NULL DEFAULT 0,
  `fameStats` text NOT NULL DEFAULT '',
  `quickSlots` varchar(64) NOT NULL DEFAULT '',
  `backpackSlots` int(11) NOT NULL DEFAULT 0,
  `createTime` timestamp NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `deathTime` timestamp NOT NULL DEFAULT '0000-00-00 00:00:00',
  `totalFame` int(11) NOT NULL DEFAULT 0,
  `lastSeen` datetime NOT NULL DEFAULT '0000-00-00 00:00:00',
  `lastLocation` varchar(128) NOT NULL DEFAULT '',
  PRIMARY KEY (`id`),
  KEY `idx_characters_acc_char` (`accId`,`charId`),
  KEY `idx_characters_acc_dead` (`accId`,`dead`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;

DROP TABLE IF EXISTS `classstats`;
CREATE TABLE `classstats` (
  `accId` int(11) NOT NULL,
  `objType` int(11) NOT NULL,
  `bestLv` int(11) NOT NULL,
  `bestFame` int(11) NOT NULL,
  PRIMARY KEY (`accId`,`objType`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;

DROP TABLE IF EXISTS `death`;
CREATE TABLE `death` (
  `accId` int(11) NOT NULL,
  `chrId` int(11) NOT NULL,
  `name` varchar(64) NOT NULL,
  `charType` int(11) NOT NULL,
  `level` int(11) NOT NULL DEFAULT '0',
  `tex1` int(11) NOT NULL,
  `tex2` int(11) NOT NULL,
  `skin` int(11) NOT NULL DEFAULT '-1',
  `items` text NOT NULL,
  `fame` int(11) NOT NULL,
  `fameStats` text NOT NULL,
  `totalFame` int(11) NOT NULL,
  `firstBorn` tinyint(1) NOT NULL,
  `killer` varchar(128) NOT NULL,
  `time` timestamp NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`accId`,`chrId`),
  KEY `idx_death_acc` (`accId`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;

DROP TABLE IF EXISTS `emails`;
CREATE TABLE `emails` (
  `accId` int(11) NOT NULL AUTO_INCREMENT,
  `name` varchar(16) COLLATE utf8_swedish_ci NOT NULL,
  `email` varchar(128) COLLATE utf8_swedish_ci NOT NULL,
  `accessKey` varchar(40) COLLATE utf8_swedish_ci DEFAULT NULL,
  PRIMARY KEY (`accId`),
  UNIQUE KEY `email` (`email`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;

DROP TABLE IF EXISTS `guilds`;
CREATE TABLE `guilds` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `name` varchar(128) NOT NULL DEFAULT 'DEFAULT_GUILD',
  `members` varchar(128) NOT NULL,
  `guildFame` int(11) NOT NULL,
  `totalGuildFame` int(11) NOT NULL,
  `level` int(11) NOT NULL,
  PRIMARY KEY (`id`,`members`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;

DROP TABLE IF EXISTS `market`;
CREATE TABLE `market` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `accId` int(11) NOT NULL,
  `status` smallint(1) NOT NULL DEFAULT '0',
  `offerItems` text NOT NULL,
  `offerData` longtext NOT NULL,
  `requestItems` text NOT NULL,
  `requestData` longtext NOT NULL,
  PRIMARY KEY (`id`),
  KEY `idx_market_status_id` (`status`,`id`),
  KEY `idx_market_acc_id` (`accId`,`id`)
) ENGINE=InnoDB AUTO_INCREMENT=7 DEFAULT CHARSET=utf8;

DROP TABLE IF EXISTS `news`;
CREATE TABLE `news` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `icon` varchar(16) NOT NULL,
  `title` varchar(128) NOT NULL,
  `text` varchar(4000) NOT NULL,
  `link` varchar(256) NOT NULL,
  `date` timestamp NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `image` varchar(256) NOT NULL DEFAULT '',
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;

DROP TABLE IF EXISTS `stats`;
CREATE TABLE `stats` (
  `accId` int(11) NOT NULL,
  `fame` int(11) NOT NULL,
  `totalFame` int(11) NOT NULL,
  `credits` int(11) NOT NULL,
  `totalCredits` int(11) NOT NULL,
  `souls` int(11) NOT NULL,
  `totalSouls` int(11) NOT NULL,
  PRIMARY KEY (`accId`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;

DROP TABLE IF EXISTS `unlockedclasses`;
CREATE TABLE `unlockedclasses` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `accId` int(11) NOT NULL,
  `class` varchar(32) CHARACTER SET utf8 COLLATE utf8_swedish_ci NOT NULL,
  `available` varchar(64) CHARACTER SET utf8 COLLATE utf8_swedish_ci NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;

DROP TABLE IF EXISTS `vaults`;
CREATE TABLE `vaults` (
  `accId` int(11) NOT NULL,
  `chestId` int(11) NOT NULL AUTO_INCREMENT,
  `items` text NOT NULL,
  `itemDatas` text NOT NULL,
  PRIMARY KEY (`accId`,`chestId`)
) ENGINE=MyISAM  DEFAULT CHARSET=utf8;
CREATE TABLE IF NOT EXISTS `type_id_moves` (`kind` varchar(16) NOT NULL, `old` int NOT NULL, `new` int NOT NULL, `accId` int NOT NULL, `applied` datetime NOT NULL, PRIMARY KEY (`kind`, `old`, `accId`)) ENGINE=InnoDB DEFAULT CHARSET=utf8;
INSERT INTO `type_id_moves` VALUES
  ('class', 769, 775, 0, UTC_TIMESTAMP()),
  ('class', 770, 782, 0, UTC_TIMESTAMP()),
  ('class', 771, 784, 0, UTC_TIMESTAMP()),
  ('class', 772, 797, 0, UTC_TIMESTAMP()),
  ('class', 773, 798, 0, UTC_TIMESTAMP()),
  ('class', 774, 799, 0, UTC_TIMESTAMP()),
  ('class', 775, 800, 0, UTC_TIMESTAMP()),
  ('class', 776, 801, 0, UTC_TIMESTAMP()),
  ('class', 777, 802, 0, UTC_TIMESTAMP()),
  ('class', 778, 803, 0, UTC_TIMESTAMP()),
  ('class', 779, 804, 0, UTC_TIMESTAMP()),
  ('class', 780, 805, 0, UTC_TIMESTAMP()),
  ('class', 781, 806, 0, UTC_TIMESTAMP()),
  ('grave', 1844, 1836, 0, UTC_TIMESTAMP()),
  ('grave', 1845, 1837, 0, UTC_TIMESTAMP());
-- Last modified by raymond at 9:47 PM EST December 6th, 2026
