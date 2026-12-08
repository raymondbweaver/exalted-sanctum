CREATE TABLE IF NOT EXISTS `accounts` (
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

CREATE TABLE IF NOT EXISTS `boards` (
  `guildId` int(11) NOT NULL,
  `text` text NOT NULL,
  PRIMARY KEY (`guildId`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;

CREATE TABLE IF NOT EXISTS `characters` (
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

CREATE TABLE IF NOT EXISTS `classstats` (
  `accId` int(11) NOT NULL,
  `objType` int(11) NOT NULL,
  `bestLv` int(11) NOT NULL,
  `bestFame` int(11) NOT NULL,
  PRIMARY KEY (`accId`,`objType`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;

CREATE TABLE IF NOT EXISTS `death` (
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

CREATE TABLE IF NOT EXISTS `emails` (
  `accId` int(11) NOT NULL AUTO_INCREMENT,
  `name` varchar(16) COLLATE utf8_swedish_ci NOT NULL,
  `email` varchar(128) COLLATE utf8_swedish_ci NOT NULL,
  `accessKey` varchar(40) COLLATE utf8_swedish_ci DEFAULT NULL,
  PRIMARY KEY (`accId`),
  UNIQUE KEY `email` (`email`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;

CREATE TABLE IF NOT EXISTS `guilds` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `name` varchar(128) NOT NULL DEFAULT 'DEFAULT_GUILD',
  `members` varchar(128) NOT NULL,
  `guildFame` int(11) NOT NULL,
  `totalGuildFame` int(11) NOT NULL,
  `level` int(11) NOT NULL,
  PRIMARY KEY (`id`,`members`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;

CREATE TABLE IF NOT EXISTS `market` (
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
) ENGINE=InnoDB DEFAULT CHARSET=utf8;

CREATE TABLE IF NOT EXISTS `news` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `icon` varchar(16) NOT NULL,
  `title` varchar(128) NOT NULL,
  `text` varchar(128) NOT NULL,
  `link` varchar(256) NOT NULL,
  `date` timestamp NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;

CREATE TABLE IF NOT EXISTS `stats` (
  `accId` int(11) NOT NULL,
  `fame` int(11) NOT NULL,
  `totalFame` int(11) NOT NULL,
  `credits` int(11) NOT NULL,
  `totalCredits` int(11) NOT NULL,
  `souls` int(11) NOT NULL,
  `totalSouls` int(11) NOT NULL,
  PRIMARY KEY (`accId`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;

CREATE TABLE IF NOT EXISTS `unlockedclasses` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `accId` int(11) NOT NULL,
  `class` varchar(32) CHARACTER SET utf8 COLLATE utf8_swedish_ci NOT NULL,
  `available` varchar(64) CHARACTER SET utf8 COLLATE utf8_swedish_ci NOT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8;

CREATE TABLE IF NOT EXISTS `vaults` (
  `accId` int(11) NOT NULL,
  `chestId` int(11) NOT NULL AUTO_INCREMENT,
  `items` text NOT NULL,
  `itemDatas` text NOT NULL,
  PRIMARY KEY (`accId`,`chestId`)
) ENGINE=MyISAM  DEFAULT CHARSET=utf8;
-- Last modified by raymond at 11:41 AM EST December 8th, 2026
