INSERT IGNORE INTO type_id_moves (kind, old, new, accId, applied)
SELECT m.kind, m.old, m.new, 0, UTC_TIMESTAMP() FROM (
  SELECT 'class' AS kind, 769 AS old, 775 AS new UNION ALL
  SELECT 'class', 770, 782 UNION ALL
  SELECT 'class', 771, 784 UNION ALL
  SELECT 'class', 772, 797 UNION ALL
  SELECT 'class', 773, 798 UNION ALL
  SELECT 'class', 774, 799 UNION ALL
  SELECT 'class', 775, 800 UNION ALL
  SELECT 'class', 776, 801 UNION ALL
  SELECT 'class', 777, 802 UNION ALL
  SELECT 'class', 778, 803 UNION ALL
  SELECT 'class', 779, 804 UNION ALL
  SELECT 'class', 780, 805 UNION ALL
  SELECT 'class', 781, 806 UNION ALL
  SELECT 'grave', 1844, 1836 UNION ALL
  SELECT 'grave', 1845, 1837
) m
WHERE NOT EXISTS (SELECT 1 FROM characters) AND NOT EXISTS (SELECT 1 FROM death) AND NOT EXISTS (SELECT 1 FROM classstats);
-- Last modified by raymond at 11:41 AM EST December 8th, 2026
