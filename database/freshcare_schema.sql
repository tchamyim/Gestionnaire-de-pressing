-- ============================================================================
-- FRESH & CARE — Script SQL de création de la base centrale MySQL (XAMPP)
-- Base : freshcare_db (14 tables, utf8mb4, InnoDB)
-- Cours : Programmation C# (.NET 10 / WPF) — KEYCE Bachelor 2 (2026-2027)
-- ============================================================================

CREATE DATABASE IF NOT EXISTS `freshcare_db`
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE `freshcare_db`;

-- (Note : la création de l'utilisateur réseau LAN est dans database/create_lan_user.sql)

-- ============================================================================
-- 1. TABLE CLIENTS (Single Table Inheritance : PARTICULIER / PROFESSIONNEL)
-- ============================================================================
CREATE TABLE IF NOT EXISTS `clients` (
    `id`                  INT           NOT NULL AUTO_INCREMENT,
    `type_client`         ENUM('PARTICULIER','PROFESSIONNEL') NOT NULL DEFAULT 'PARTICULIER',
    `nom`                 VARCHAR(100)  NOT NULL,
    `prenom`              VARCHAR(100)  NULL,
    `raison_sociale`      VARCHAR(150)  NULL,
    `niu`                 VARCHAR(60)   NULL,
    `telephone`           VARCHAR(30)   NOT NULL,
    `whatsapp`            VARCHAR(30)   NULL,
    `email`               VARCHAR(180)  NULL,
    `rue`                 VARCHAR(150)  NOT NULL DEFAULT '',
    `quartier`            VARCHAR(100)  NOT NULL DEFAULT '',
    `ville`               VARCHAR(100)  NOT NULL DEFAULT 'Yaoundé',
    `repere`              VARCHAR(150)  NULL,
    `preferences_lavage`  TEXT          NULL,
    `points_fidelite`     INT           NOT NULL DEFAULT 0,
    `taux_remise_negocie` DECIMAL(5,4)  NOT NULL DEFAULT 0.0000,
    `plafond_credit`      DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    `date_inscription`    DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (`id`),
    INDEX `idx_clients_telephone` (`telephone`),
    INDEX `idx_clients_nom` (`nom`)
) ENGINE=InnoDB;

-- ============================================================================
-- 2. TABLE EMPLOYES (Authentification BCrypt + RBAC + Verrouillage 5 échecs)
-- ============================================================================
CREATE TABLE IF NOT EXISTS `employes` (
    `id`                  INT           NOT NULL AUTO_INCREMENT,
    `matricule`           VARCHAR(30)   NOT NULL,
    `nom`                 VARCHAR(100)  NOT NULL,
    `prenom`              VARCHAR(100)  NOT NULL,
    `telephone`           VARCHAR(30)   NOT NULL,
    `email`               VARCHAR(180)  NULL,
    `login`               VARCHAR(80)   NOT NULL,
    `mot_de_passe_hash`   VARCHAR(255)  NOT NULL,
    `role`                ENUM('ADMIN','RECEPTION','ATELIER','LIVREUR') NOT NULL DEFAULT 'RECEPTION',
    `est_actif`           TINYINT(1)    NOT NULL DEFAULT 1,
    `tentatives_echouees` INT           NOT NULL DEFAULT 0,
    `verrouille_jusqua`   DATETIME      NULL,
    `date_embauche`       DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (`id`),
    UNIQUE KEY `uk_employes_matricule` (`matricule`),
    UNIQUE KEY `uk_employes_login` (`login`)
) ENGINE=InnoDB;

-- ============================================================================
-- 3. TABLE TARIFS_REFERENCE (Grille tarifaire FCFA)
-- ============================================================================
CREATE TABLE IF NOT EXISTS `tarifs_reference` (
    `id`                  INT           NOT NULL AUTO_INCREMENT,
    `code`                VARCHAR(30)   NOT NULL,
    `designation`         VARCHAR(120)  NOT NULL,
    `categorie`           ENUM('COURANT','DELICAT','MAISON') NOT NULL,
    `prix_base`           DECIMAL(12,2) NOT NULL,
    `coefficient_defaut`  DECIMAL(5,2)  NOT NULL DEFAULT 1.00,
    PRIMARY KEY (`id`),
    UNIQUE KEY `uk_tarifs_code` (`code`)
) ENGINE=InnoDB;

-- ============================================================================
-- 4. TABLE COMMANDES (Dépôts, Express, Contrôle qualité, Emplacement cintre, HMAC)
-- ============================================================================
CREATE TABLE IF NOT EXISTS `commandes` (
    `id`                    INT           NOT NULL AUTO_INCREMENT,
    `numero`                VARCHAR(30)   NOT NULL,
    `client_id`             INT           NOT NULL,
    `employe_createur_id`   INT           NOT NULL,
    `date_depot`            DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `date_retrait_prevue`   DATETIME      NOT NULL,
    `date_retrait_effectif` DATETIME      NULL,
    `est_express`           TINYINT(1)    NOT NULL DEFAULT 0,
    `mode_restitution`      ENUM('COMPTOIR','LIVRAISON') NOT NULL DEFAULT 'COMPTOIR',
    `frais_livraison`       DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    `emplacement_cintre`    VARCHAR(40)   NULL,
    `statut`                ENUM('DEPOSEE','EN_LAVAGE','EN_BLANCHIMENT','EN_SECHAGE','EN_REPASSAGE','CONTROLE_QUALITE','PRETE','EN_LIVRAISON','LIVREE','ANNULEE') NOT NULL DEFAULT 'DEPOSEE',
    `taux_remise_applique`  DECIMAL(5,4)  NOT NULL DEFAULT 0.0000,
    `montant_total`         DECIMAL(12,2) NOT NULL DEFAULT 0.00,
    `signature_qr_hmac`     VARCHAR(128)  NOT NULL DEFAULT '',
    PRIMARY KEY (`id`),
    UNIQUE KEY `uk_commandes_numero` (`numero`),
    INDEX `idx_commandes_statut` (`statut`),
    INDEX `idx_commandes_client` (`client_id`),
    INDEX `idx_commandes_date_retrait` (`date_retrait_prevue`),
    INDEX `idx_commandes_date_depot` (`date_depot`),
    CONSTRAINT `fk_commandes_client`  FOREIGN KEY (`client_id`)           REFERENCES `clients`(`id`)  ON DELETE RESTRICT,
    CONSTRAINT `fk_commandes_employe` FOREIGN KEY (`employe_createur_id`) REFERENCES `employes`(`id`) ON DELETE RESTRICT
) ENGINE=InnoDB;

-- ============================================================================
-- 5. TABLE ARTICLES_COMMANDE (Polymorphisme : COURANT / DELICAT / MAISON)
-- ============================================================================
CREATE TABLE IF NOT EXISTS `articles_commande` (
    `id`                   INT           NOT NULL AUTO_INCREMENT,
    `commande_id`          INT           NOT NULL,
    `categorie`            ENUM('COURANT','DELICAT','MAISON') NOT NULL,
    `code`                 VARCHAR(30)   NOT NULL,
    `designation`          VARCHAR(120)  NOT NULL,
    `traitement`           ENUM('LAVAGE_SIMPLE','LAVAGE_REPASSAGE','NETTOYAGE_A_SEC','BLANCHIMENT','REPASSAGE_SEUL','DETACHAGE_SPECIAL') NOT NULL DEFAULT 'LAVAGE_REPASSAGE',
    `couleur`              VARCHAR(50)   NULL,
    `matiere`              VARCHAR(60)   NULL,
    `quantite`             INT           NOT NULL DEFAULT 1,
    `poids_kg`             DECIMAL(8,2)  NOT NULL DEFAULT 0.00,
    `prix_unitaire_ou_kg`  DECIMAL(12,2) NOT NULL,
    `coefficient_delicat`  DECIMAL(5,2)  NOT NULL DEFAULT 1.00,
    `observations`         TEXT          NULL,
    `montant_ligne`        DECIMAL(12,2) NOT NULL,
    PRIMARY KEY (`id`),
    INDEX `idx_articles_commande` (`commande_id`),
    CONSTRAINT `fk_articles_commande` FOREIGN KEY (`commande_id`) REFERENCES `commandes`(`id`) ON DELETE CASCADE
) ENGINE=InnoDB;

-- ============================================================================
-- 6. TABLE PHOTOS_ARTICLES (Capture Webcam + Signature Locale + Gemini Vision)
-- ============================================================================
CREATE TABLE IF NOT EXISTS `photos_articles` (
    `id`               INT          NOT NULL AUTO_INCREMENT,
    `article_id`       INT          NOT NULL,
    `chemin_fichier`   VARCHAR(300) NOT NULL,
    `signature_locale` TEXT         NOT NULL,
    `description_ia`   TEXT         NULL,
    `date_capture`     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (`id`),
    INDEX `idx_photos_article_capture` (`article_id`, `date_capture`),
    CONSTRAINT `fk_photos_article` FOREIGN KEY (`article_id`) REFERENCES `articles_commande`(`id`) ON DELETE CASCADE
) ENGINE=InnoDB;

-- ============================================================================
-- 7. TABLE PAIEMENTS (Multi-modes + Signature QR HMAC)
-- ============================================================================
CREATE TABLE IF NOT EXISTS `paiements` (
    `id`                INT           NOT NULL AUTO_INCREMENT,
    `commande_id`       INT           NOT NULL,
    `employe_id`        INT           NOT NULL,
    `date_paiement`     DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `montant`           DECIMAL(12,2) NOT NULL,
    `mode_paiement`     ENUM('ESPECES','MOBILE_MONEY','CARTE_BANCAIRE','VIREMENT') NOT NULL DEFAULT 'ESPECES',
    `signature_qr_hmac` VARCHAR(128)  NOT NULL DEFAULT '',
    PRIMARY KEY (`id`),
    INDEX `idx_paiements_commande` (`commande_id`),
    INDEX `idx_paiements_date` (`date_paiement`),
    CONSTRAINT `fk_paiements_commande` FOREIGN KEY (`commande_id`) REFERENCES `commandes`(`id`) ON DELETE RESTRICT,
    CONSTRAINT `fk_paiements_employe`  FOREIGN KEY (`employe_id`)  REFERENCES `employes`(`id`)  ON DELETE RESTRICT
) ENGINE=InnoDB;

-- ============================================================================
-- 8. TABLE MOUVEMENTS_CAISSE (Entrées / Sorties manuelles du tiroir espèces)
-- ============================================================================
CREATE TABLE IF NOT EXISTS `mouvements_caisse` (
    `id`             INT           NOT NULL AUTO_INCREMENT,
    `employe_id`     INT           NOT NULL,
    `date_mouvement` DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `type_mouvement` ENUM('ENTREE','SORTIE') NOT NULL,
    `montant`        DECIMAL(12,2) NOT NULL,
    `motif`          VARCHAR(200)  NOT NULL,
    PRIMARY KEY (`id`),
    INDEX `idx_mvt_date` (`date_mouvement`),
    CONSTRAINT `fk_mvt_employe` FOREIGN KEY (`employe_id`) REFERENCES `employes`(`id`) ON DELETE RESTRICT
) ENGINE=InnoDB;

-- ============================================================================
-- 9. TABLE LIVRAISONS (Collectes & Livraisons, Lieux, Créneaux horaires, Livreur)
-- ============================================================================
CREATE TABLE IF NOT EXISTS `livraisons` (
    `id`                       INT          NOT NULL AUTO_INCREMENT,
    `commande_id`              INT          NULL,
    `client_id`                INT          NOT NULL,
    `livreur_id`               INT          NOT NULL,
    `type_mission`             ENUM('COLLECTE','LIVRAISON') NOT NULL DEFAULT 'LIVRAISON',
    `rue`                      VARCHAR(150) NOT NULL DEFAULT '',
    `quartier`                 VARCHAR(100) NOT NULL,
    `ville`                    VARCHAR(100) NOT NULL DEFAULT 'Yaoundé',
    `repere`                   VARCHAR(150) NULL,
    `date_livraison_prevue`    DATE         NOT NULL,
    `creneau_horaire`          VARCHAR(40)  NOT NULL,
    `statut`                   ENUM('PLANIFIEE','EN_COURS','LIVREE','ECHEC_CLIENT_ABSENT') NOT NULL DEFAULT 'PLANIFIEE',
    `date_livraison_effective` DATETIME     NULL,
    `preuve_commentaire`       TEXT         NULL,
    PRIMARY KEY (`id`),
    INDEX `idx_livraisons_livreur` (`livreur_id`, `date_livraison_prevue`),
    INDEX `idx_livraisons_planning` (`date_livraison_prevue`, `creneau_horaire`),
    CONSTRAINT `fk_livraisons_commande` FOREIGN KEY (`commande_id`) REFERENCES `commandes`(`id`) ON DELETE SET NULL,
    CONSTRAINT `fk_livraisons_client`   FOREIGN KEY (`client_id`)   REFERENCES `clients`(`id`)   ON DELETE RESTRICT,
    CONSTRAINT `fk_livraisons_livreur`  FOREIGN KEY (`livreur_id`)  REFERENCES `employes`(`id`)  ON DELETE RESTRICT
) ENGINE=InnoDB;

-- ============================================================================
-- 10. TABLE INCIDENTS (Réclamations clients & Reprises contrôle qualité)
-- ============================================================================
CREATE TABLE IF NOT EXISTS `incidents` (
    `id`              INT      NOT NULL AUTO_INCREMENT,
    `commande_id`     INT      NOT NULL,
    `article_id`      INT      NULL,
    `employe_id`      INT      NOT NULL,
    `categorie`       ENUM('TACHE_PERSISTANTE','VETEMENT_ABIME','RETARD','REPRISE_QUALITE','ERREUR_LIVRAISON','AUTRE') NOT NULL DEFAULT 'REPRISE_QUALITE',
    `description`     TEXT     NOT NULL,
    `statut`          ENUM('OUVERT','EN_COURS','RESOLU') NOT NULL DEFAULT 'OUVERT',
    `resolution`      TEXT     NULL,
    `date_creation`   DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `date_resolution` DATETIME NULL,
    PRIMARY KEY (`id`),
    INDEX `idx_incidents_statut` (`statut`),
    INDEX `idx_incidents_date_creation` (`date_creation`),
    CONSTRAINT `fk_incidents_commande` FOREIGN KEY (`commande_id`) REFERENCES `commandes`(`id`)         ON DELETE CASCADE,
    CONSTRAINT `fk_incidents_article`  FOREIGN KEY (`article_id`)  REFERENCES `articles_commande`(`id`) ON DELETE SET NULL,
    CONSTRAINT `fk_incidents_employe`  FOREIGN KEY (`employe_id`)  REFERENCES `employes`(`id`)          ON DELETE RESTRICT
) ENGINE=InnoDB;

-- ============================================================================
-- 11. TABLE MACHINES (Parc matériel de la laverie)
-- ============================================================================
CREATE TABLE IF NOT EXISTS `machines` (
    `id`                        INT          NOT NULL AUTO_INCREMENT,
    `reference`                 VARCHAR(40)  NOT NULL,
    `nom`                       VARCHAR(100) NOT NULL,
    `type_machine`              ENUM('LAVEUSE','SECHOIR','PRESSE','DETACHEUSE') NOT NULL,
    `capacite_kg`               DECIMAL(6,2) NOT NULL DEFAULT 10.00,
    `etat`                      ENUM('DISPONIBLE','EN_MARCHE','EN_MAINTENANCE','EN_PANNE') NOT NULL DEFAULT 'DISPONIBLE',
    `date_derniere_maintenance` DATETIME     NULL,
    PRIMARY KEY (`id`),
    UNIQUE KEY `uk_machines_ref` (`reference`)
) ENGINE=InnoDB;

-- ============================================================================
-- 12. TABLE CONSOMMABLES (Stocks atelier & alertes)
-- ============================================================================
CREATE TABLE IF NOT EXISTS `consommables` (
    `id`             INT           NOT NULL AUTO_INCREMENT,
    `nom`            VARCHAR(100)  NOT NULL,
    `unite`          VARCHAR(20)   NOT NULL,
    `quantite_stock` DECIMAL(10,2) NOT NULL DEFAULT 0.00,
    `seuil_alerte`   DECIMAL(10,2) NOT NULL DEFAULT 5.00,
    `derniere_maj`   DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    PRIMARY KEY (`id`),
    UNIQUE KEY `uk_consommables_nom` (`nom`)
) ENGINE=InnoDB;

-- Historique immuable des entrées et sorties de consommables.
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
    INDEX `idx_mouvements_date` (`date_mouvement`),
    CONSTRAINT `fk_mouvement_consommable` FOREIGN KEY (`consommable_id`) REFERENCES `consommables`(`id`) ON DELETE RESTRICT,
    CONSTRAINT `fk_mouvement_employe` FOREIGN KEY (`employe_id`) REFERENCES `employes`(`id`) ON DELETE RESTRICT,
    CONSTRAINT `ck_mouvement_quantite_positive` CHECK (`quantite` > 0)
) ENGINE=InnoDB;

-- ============================================================================
-- 13. TABLE LICENCES (Essai serveur anti-triche + Clés d'activation)
-- ============================================================================
CREATE TABLE IF NOT EXISTS `licences` (
    `id`                     INT          NOT NULL AUTO_INCREMENT,
    `cle_activation`         VARCHAR(64)  NOT NULL,
    `empreinte_installation` VARCHAR(128) NOT NULL,
    `est_essai`              TINYINT(1)   NOT NULL DEFAULT 1,
    `date_debut`             DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `date_expiration`        DATETIME     NOT NULL,
    `max_postes`             INT          NOT NULL DEFAULT 5,
    `est_revoquee`           TINYINT(1)   NOT NULL DEFAULT 0,
    PRIMARY KEY (`id`),
    UNIQUE KEY `uk_licences_cle` (`cle_activation`),
    INDEX `idx_licences_empreinte` (`empreinte_installation`)
) ENGINE=InnoDB;

-- ============================================================================
-- 14. TABLE JOURNAL_AUDIT (Append-only — Traçabilité complète)
-- ============================================================================
CREATE TABLE IF NOT EXISTS `journal_audit` (
    `id`          BIGINT       NOT NULL AUTO_INCREMENT,
    `date_action` DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `employe_id`  INT          NULL,
    `nom_poste`   VARCHAR(100) NOT NULL,
    `type_action` VARCHAR(50)  NOT NULL,
    `details`     TEXT         NOT NULL,
    PRIMARY KEY (`id`),
    INDEX `idx_audit_date` (`date_action`),
    INDEX `idx_audit_type` (`type_action`),
    CONSTRAINT `fk_audit_employe` FOREIGN KEY (`employe_id`) REFERENCES `employes`(`id`) ON DELETE SET NULL
) ENGINE=InnoDB;

-- ============================================================================
-- DONNÉES DE DÉMARRAGE (Exemples modifiables dans l'application)
-- ============================================================================
INSERT IGNORE INTO `tarifs_reference` (`code`, `designation`, `categorie`, `prix_base`, `coefficient_defaut`) VALUES
('CHEM-01', 'Chemise / Chemisier',      'COURANT', 1000.00, 1.00),
('PANT-01', 'Pantalon classique',       'COURANT', 1200.00, 1.00),
('TSHT-01', 'T-shirt / Polo',           'COURANT',  800.00, 1.00),
('COST-01', 'Costume 2 pièces',         'DELICAT', 4000.00, 1.25),
('ROBE-01', 'Robe de soirée / Soie',    'DELICAT', 3500.00, 1.30),
('COUE-01', 'Couette / Couverture (kg)','MAISON',  1500.00, 1.00),
('RIDE-01', 'Rideaux (kg)',             'MAISON',  1200.00, 1.00);

INSERT IGNORE INTO `machines` (`reference`, `nom`, `type_machine`, `capacite_kg`, `etat`) VALUES
('LAV-01', 'Laveuse Industrielle A', 'LAVEUSE', 18.00, 'DISPONIBLE'),
('SEC-01', 'Séchoir Rotatif B',      'SECHOIR', 15.00, 'DISPONIBLE'),
('PRS-01', 'Table à repasser vapeur','PRESSE',   0.00, 'DISPONIBLE');

INSERT IGNORE INTO `consommables` (`nom`, `unite`, `quantite_stock`, `seuil_alerte`) VALUES
('Lessive liquide pro', 'L',     25.00, 5.00),
('Détachant textile',   'L',      8.00, 2.00),
('Cintres métalliques', 'pièce', 150.00, 30.00),
('Housses plastiques',  'pièce', 120.00, 25.00);

-- Clé de licence complète de démonstration (valable 1 an, 5 postes)
INSERT IGNORE INTO `licences` (`cle_activation`, `empreinte_installation`, `est_essai`, `date_debut`, `date_expiration`, `max_postes`, `est_revoquee`) VALUES
('FCARE-2026-KEYC-B2OK', 'DEMO-AVAILABLE', 0, NOW(), DATE_ADD(NOW(), INTERVAL 365 DAY), 5, 0);
