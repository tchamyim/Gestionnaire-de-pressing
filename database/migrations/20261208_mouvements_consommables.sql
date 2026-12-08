-- À exécuter une fois sur une base FreshCare existante pour journaliser les stocks.
CREATE TABLE IF NOT EXISTS `mouvements_consommables` (
    `id`                INT           NOT NULL AUTO_INCREMENT,
    `consommable_id`    INT           NOT NULL,
    `employe_id`        INT           NOT NULL,
    `type_mouvement`    ENUM('ENTREE','SORTIE') NOT NULL,
    `quantite`          DECIMAL(10,2) NOT NULL,
    `date_mouvement`    DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `motif`             VARCHAR(255)  NOT NULL,
    PRIMARY KEY (`id`),
    INDEX `idx_mouvements_consommable_date` (`consommable_id`, `date_mouvement`),
    CONSTRAINT `fk_mouvement_consommable` FOREIGN KEY (`consommable_id`) REFERENCES `consommables`(`id`) ON DELETE RESTRICT,
    CONSTRAINT `fk_mouvement_employe` FOREIGN KEY (`employe_id`) REFERENCES `employes`(`id`) ON DELETE RESTRICT,
    CONSTRAINT `ck_mouvement_quantite_positive` CHECK (`quantite` > 0)
) ENGINE=InnoDB;
