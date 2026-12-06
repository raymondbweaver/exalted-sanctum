CREATE TABLE IF NOT EXISTS shopPurchases (accId INT NOT NULL, offer VARCHAR(96) NOT NULL, bought INT NOT NULL DEFAULT 0, sinceLegendary INT NOT NULL DEFAULT 0, PRIMARY KEY (accId, offer)) ENGINE=InnoDB DEFAULT CHARSET=utf8;
-- Last modified by raymond at 12:52 AM EST December 6th, 2026
