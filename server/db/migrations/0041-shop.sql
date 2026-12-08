CREATE TABLE IF NOT EXISTS shopPurchases (accId INT NOT NULL, offer VARCHAR(96) NOT NULL, bought INT NOT NULL DEFAULT 0, sinceLegendary INT NOT NULL DEFAULT 0, PRIMARY KEY (accId, offer)) ENGINE=InnoDB DEFAULT CHARSET=utf8;
-- Last modified by raymond at 11:41 AM EST December 8th, 2026
