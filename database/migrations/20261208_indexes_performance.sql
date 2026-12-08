-- Index complémentaires pour les écrans et résumés utilisés fréquemment.
-- Cette migration est relançable : chaque index est créé seulement s'il manque.
-- À exécuter sur freshcare_db avec un compte autorisé à modifier les tables.

SET @freshcare_index_sql = IF(
    (SELECT COUNT(*) FROM information_schema.statistics
     WHERE table_schema = DATABASE() AND table_name = 'commandes'
       AND index_name = 'idx_commandes_date_retrait') = 0,
    'CREATE INDEX `idx_commandes_date_retrait` ON `commandes` (`date_retrait_prevue`)',
    'SELECT 1'
);
PREPARE freshcare_stmt FROM @freshcare_index_sql;
EXECUTE freshcare_stmt;
DEALLOCATE PREPARE freshcare_stmt;

SET @freshcare_index_sql = IF(
    (SELECT COUNT(*) FROM information_schema.statistics
     WHERE table_schema = DATABASE() AND table_name = 'commandes'
       AND index_name = 'idx_commandes_date_depot') = 0,
    'CREATE INDEX `idx_commandes_date_depot` ON `commandes` (`date_depot`)',
    'SELECT 1'
);
PREPARE freshcare_stmt FROM @freshcare_index_sql;
EXECUTE freshcare_stmt;
DEALLOCATE PREPARE freshcare_stmt;

SET @freshcare_index_sql = IF(
    (SELECT COUNT(*) FROM information_schema.statistics
     WHERE table_schema = DATABASE() AND table_name = 'livraisons'
       AND index_name = 'idx_livraisons_planning') = 0,
    'CREATE INDEX `idx_livraisons_planning` ON `livraisons` (`date_livraison_prevue`, `creneau_horaire`)',
    'SELECT 1'
);
PREPARE freshcare_stmt FROM @freshcare_index_sql;
EXECUTE freshcare_stmt;
DEALLOCATE PREPARE freshcare_stmt;

SET @freshcare_index_sql = IF(
    (SELECT COUNT(*) FROM information_schema.statistics
     WHERE table_schema = DATABASE() AND table_name = 'photos_articles'
       AND index_name = 'idx_photos_article_capture') = 0,
    'CREATE INDEX `idx_photos_article_capture` ON `photos_articles` (`article_id`, `date_capture`)',
    'SELECT 1'
);
PREPARE freshcare_stmt FROM @freshcare_index_sql;
EXECUTE freshcare_stmt;
DEALLOCATE PREPARE freshcare_stmt;

SET @freshcare_index_sql = IF(
    (SELECT COUNT(*) FROM information_schema.statistics
     WHERE table_schema = DATABASE() AND table_name = 'incidents'
       AND index_name = 'idx_incidents_date_creation') = 0,
    'CREATE INDEX `idx_incidents_date_creation` ON `incidents` (`date_creation`)',
    'SELECT 1'
);
PREPARE freshcare_stmt FROM @freshcare_index_sql;
EXECUTE freshcare_stmt;
DEALLOCATE PREPARE freshcare_stmt;

SET @freshcare_index_sql = IF(
    (SELECT COUNT(*) FROM information_schema.statistics
     WHERE table_schema = DATABASE() AND table_name = 'mouvements_consommables'
       AND index_name = 'idx_mouvements_date') = 0,
    'CREATE INDEX `idx_mouvements_date` ON `mouvements_consommables` (`date_mouvement`)',
    'SELECT 1'
);
PREPARE freshcare_stmt FROM @freshcare_index_sql;
EXECUTE freshcare_stmt;
DEALLOCATE PREPARE freshcare_stmt;
