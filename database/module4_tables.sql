-- ─────────────────────────────────────────────────────────────────────────────
-- Module 4 (Junior) — Tables de la caisse, à intégrer par Josiane dans
-- database/freshcare_schema.sql (T0.2). Base : freshcare_db (MySQL/MariaDB XAMPP).
-- Adapter les noms des tables référencées (commandes, employes) si besoin.
-- ─────────────────────────────────────────────────────────────────────────────

-- Paiements des clients (acomptes et soldes). On ne fait que des INSERT :
-- un paiement enregistré n'est jamais modifié (traçabilité).
CREATE TABLE IF NOT EXISTS paiements (
    Id              INT            NOT NULL AUTO_INCREMENT,
    CommandeId      INT            NOT NULL,
    EmployeId       INT            NOT NULL,
    DatePaiement    DATETIME       NOT NULL,          -- à la seconde (pas de fractions : le QR en dépend)
    Montant         DECIMAL(12,2)  NOT NULL,
    Mode            INT            NOT NULL,          -- 0=Especes, 1=MobileMoney, 2=Carte, 3=Virement
    SignatureQrHmac VARCHAR(64)    NOT NULL,          -- signature HMAC-SHA256 du QR du reçu
    PRIMARY KEY (Id),
    UNIQUE KEY uq_paiements_signature (SignatureQrHmac),
    KEY idx_paiements_commande (CommandeId),
    KEY idx_paiements_date (DatePaiement),
    CONSTRAINT ck_paiements_montant CHECK (Montant > 0),
    CONSTRAINT fk_paiements_commande FOREIGN KEY (CommandeId) REFERENCES commandes (Id),
    CONSTRAINT fk_paiements_employe FOREIGN KEY (EmployeId) REFERENCES employes (Id)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci;

-- Entrées / sorties manuelles du tiroir-caisse espèces (fond de caisse, achats, versement banque…).
CREATE TABLE IF NOT EXISTS mouvements_caisse (
    Id            INT            NOT NULL AUTO_INCREMENT,
    EmployeId     INT            NOT NULL,
    DateMouvement DATETIME       NOT NULL,
    Type          INT            NOT NULL,            -- 0=Entree, 1=Sortie
    Montant       DECIMAL(12,2)  NOT NULL,
    Motif         VARCHAR(120)   NOT NULL,
    PRIMARY KEY (Id),
    KEY idx_mouvements_date (DateMouvement),
    CONSTRAINT ck_mouvements_montant CHECK (Montant > 0),
    CONSTRAINT fk_mouvements_employe FOREIGN KEY (EmployeId) REFERENCES employes (Id)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci;

-- Le rapport Z n'a pas de table : il est recalculé à la demande à partir de ces deux tables.
