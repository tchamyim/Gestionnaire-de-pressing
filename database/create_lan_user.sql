-- ============================================================================
-- FRESH & CARE — Création de l'utilisateur réseau LAN (à exécuter 1 seule fois)
-- Si XAMPP affiche l'erreur Aria #1030, réparer d'abord les tables système :
--   REPAIR TABLE mysql.global_priv, mysql.db, mysql.tables_priv;
-- ============================================================================

CREATE USER IF NOT EXISTS 'freshcare_app'@'%' IDENTIFIED BY 'FreshCare2026!';
GRANT SELECT, INSERT, UPDATE, DELETE ON `freshcare_db`.* TO 'freshcare_app'@'%';
FLUSH PRIVILEGES;
