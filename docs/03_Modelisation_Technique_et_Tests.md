# Modélisation Technique — BDD MySQL (XAMPP), Sécurité, WPF Fresh & Care, IA Naya et Tests

Ce document fournit les spécifications techniques complètes pour implémenter **Fresh & Care** en **C# 14 / .NET 10 LTS / WPF (XAML + MVVM)** avec une **base de données MySQL centrale (`freshcare_db` sous XAMPP)**.

---

## 1. Modèle Relationnel de la Base de Données (`freshcare_db` — 14 tables)

### 1.1 Schéma Entité-Relation (MLD / ERD)

```mermaid
erDiagram
    CLIENTS {
        int id PK
        varchar type_client "PARTICULIER | PROFESSIONNEL"
        varchar nom
        varchar prenom
        varchar raison_sociale
        varchar niu
        varchar telephone
        varchar whatsapp
        varchar email
        varchar rue
        varchar quartier
        varchar ville
        text preferences_lavage
        int points_fidelite
        decimal taux_remise_negocie
        decimal plafond_credit
        datetime date_inscription
    }

    EMPLOYES {
        int id PK
        varchar matricule UK
        varchar nom
        varchar prenom
        varchar telephone
        varchar email
        varchar login UK
        varchar mot_de_passe_hash
        varchar role "ADMIN | RECEPTION | ATELIER | LIVREUR"
        boolean est_actif
        int tentatives_echouees
        datetime verrouille_jusqua
        datetime date_embauche
    }

    TARIFS_REFERENCE {
        int id PK
        varchar code UK
        varchar designation
        varchar categorie "COURANT | DELICAT | MAISON"
        decimal prix_base
        decimal coefficient_defaut
    }

    COMMANDES {
        int id PK
        varchar numero UK
        int client_id FK
        int employe_createur_id FK
        datetime date_depot
        datetime date_retrait_prevue
        datetime date_retrait_effectif
        boolean est_express
        varchar mode_restitution "COMPTOIR | LIVRAISON"
        decimal frais_livraison
        varchar emplacement_cintre
        varchar statut
        decimal taux_remise_applique
        decimal montant_total
        varchar signature_qr_hmac
    }

    ARTICLES_COMMANDE {
        int id PK
        int commande_id FK
        varchar categorie "COURANT | DELICAT | MAISON"
        varchar code
        varchar designation
        varchar traitement
        varchar couleur
        varchar matiere
        int quantite
        decimal poids_kg
        decimal prix_unitaire_ou_kg
        decimal coefficient_delicat
        text observations
        decimal montant_ligne
    }

    PHOTOS_ARTICLES {
        int id PK
        int article_id FK
        varchar chemin_fichier
        text signature_locale
        text description_ia
        datetime date_capture
    }

    PAIEMENTS {
        int id PK
        int commande_id FK
        int employe_id FK
        datetime date_paiement
        decimal montant
        varchar mode_paiement "ESPECES | MOBILE_MONEY | CARTE | VIREMENT"
        varchar signature_qr_hmac
    }

    MOUVEMENTS_CAISSE {
        int id PK
        int employe_id FK
        datetime date_mouvement
        varchar type_mouvement "ENTREE | SORTIE"
        decimal montant
        varchar motif
    }

    LIVRAISONS {
        int id PK
        int commande_id FK
        int client_id FK
        int livreur_id FK
        varchar type_mission "COLLECTE | LIVRAISON"
        varchar rue
        varchar quartier
        varchar ville
        varchar repere
        date date_livraison_prevue
        varchar creneau_horaire
        varchar statut "PLANIFIEE | EN_COURS | LIVREE | ECHEC"
        datetime date_livraison_effective
        text preuve_commentaire
    }

    INCIDENTS {
        int id PK
        int commande_id FK
        int article_id FK
        int employe_id FK
        varchar categorie
        text description
        varchar statut "OUVERT | EN_COURS | RESOLU"
        text resolution
        datetime date_creation
        datetime date_resolution
    }

    MACHINES {
        int id PK
        varchar reference UK
        varchar nom
        varchar type_machine "LAVEUSE | SECHOIR | PRESSE | DETACHEUSE"
        decimal capacite_kg
        varchar etat "DISPONIBLE | EN_MARCHE | MAINTENANCE | PANNE"
        datetime date_derniere_maintenance
    }

    CONSOMMABLES {
        int id PK
        varchar nom UK
        varchar unite
        decimal quantite_stock
        decimal seuil_alerte
        datetime derniere_maj
    }

    LICENCES {
        int id PK
        varchar cle_activation UK
        varchar empreinte_installation
        boolean est_essai
        datetime date_debut
        datetime date_expiration
        int max_postes
        boolean est_revoquee
    }

    JOURNAL_AUDIT {
        bigint id PK
        datetime date_action
        int employe_id FK
        varchar nom_poste
        varchar type_action
        text details
    }

    CLIENTS ||--o{ COMMANDES : "passe"
    EMPLOYES ||--o{ COMMANDES : "enregistre"
    COMMANDES ||--|{ ARTICLES_COMMANDE : "contient"
    ARTICLES_COMMANDE ||--o{ PHOTOS_ARTICLES : "documente"
    COMMANDES ||--o{ PAIEMENTS : "reglee par"
    EMPLOYES ||--o{ PAIEMENTS : "encaisse"
    EMPLOYES ||--o{ MOUVEMENTS_CAISSE : "saisit"
    COMMANDES ||--o{ INCIDENTS : "genere"
    COMMANDES |o--o| LIVRAISONS : "mission"
    EMPLOYES ||--o{ LIVRAISONS : "effectue"
    EMPLOYES |o--o{ JOURNAL_AUDIT : "trace"
```

### 1.2 Configuration du serveur MySQL central (XAMPP en réseau local)
1. **Un PC du groupe héberge XAMPP (MySQL démarré)**.
2. Création de la base `freshcare_db` et de l'utilisateur réseau dans phpMyAdmin :
   ```sql
   CREATE DATABASE IF NOT EXISTS freshcare_db CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
   CREATE USER 'freshcare_app'@'%' IDENTIFIED BY 'FreshCare2026!';
   GRANT SELECT, INSERT, UPDATE, DELETE ON freshcare_db.* TO 'freshcare_app'@'%';
   FLUSH PRIVILEGES;
   ```
3. **Pare-feu Windows** sur le PC serveur : ouvrir le port TCP **3306** en entrée (profil Réseau Privé).
4. **Configuration locale sur chaque poste** (`appsettings.local.json`, ignoré par Git) :
   ```json
   {
     "ConnectionStrings": {
       "FreshCareMySql": "Server=192.168.1.50;Port=3306;Database=freshcare_db;Uid=freshcare_app;Pwd=FreshCare2026!;"
     },
     "Storage": {
       "DossierPhotos": "\\\\192.168.1.50\\FreshCarePhotos"
     },
     "Security": {
       "HmacSecretKey": "CLE_SECRETE_PARTAGEE_ENTRE_POSTES"
     },
     "Smtp": {
       "Host": "smtp.gmail.com",
       "Port": 587,
       "Email": "fresh.care@exemple.com",
       "AppPassword": "MOT_DE_PASSE_APPLICATION"
     },
     "IA": {
       "GeminiApiKey": "VOTRE_CLE_API_GEMINI",
       "PrefererCloud": true,
       "TimeoutSecondes": 8
     }
   }
   ```

---

## 2. Architecture de sécurité détaillée

- **Authentification & RBAC** : mots de passe hachés avec **`BCrypt.HashPassword(mdp, workFactor: 11)`**, verrouillage 15 min après 5 échecs, vérification des droits dans la couche `Services` (pas uniquement dans les vues WPF).
- **Intégrité des Factures & Reçus PDF (QR Code HMAC-SHA256)** :
  - Payload QR : `FC|CMD-2026-0042|15500|10000|2026-12-07T10:15:00|<HMAC-SHA256>`
  - Vérification croisée : recalcul HMAC + comparaison avec l'enregistrement MySQL → détection immédiate de toute falsification.
- **Licence & Essai limité anti-triche** : `date_debut = NOW()` et `date_expiration = DATE_ADD(NOW(), INTERVAL 10 MINUTE)` calculés par le serveur MySQL ; impossible de tricher en changeant l'heure Windows.
- **Journal d'audit (`journal_audit`)** : table en ajout seul traçant connexions, dépôts, changements d'état, reprises qualité, paiements, mouvements de caisse, incidents, annulations, tarifs, licences et commandes Naya.

---

## 3. Architecture IA Hybride Naya (Local ↔ Google Gemini)

- **Vision (`ServiceVisionHybride`)** :
  - *Au dépôt* : photo webcam compressée (JPEG ≤ 1024 px) → calcul **local** immédiat d'une signature couleur/forme (`OpenCvSharp4`) + description **Gemini Vision** si Internet est disponible.
  - *À la recherche* : comparaison via Gemini Vision (en ligne) avec **bascule automatique** sur `MoteurVisionLocal` (hors-ligne / timeout) → **Top 3** des articles actifs correspondants.
- **Vocal (`ServiceVocalNayaHybride`)** :
  - *Mode Local* : `System.Speech.Recognition` (français Windows) + synthèse vocale `SpeechSynthesizer` (Naya répond à voix haute).
  - *Mode Cloud* : enregistrement micro (`NAudio`) → **Gemini API** retournant une intention JSON stricte (`VERIFIER_COMMANDE`, `ENVOYER_MAIL_PRETE`, `STATS_RETARDS`, `CA_JOUR`). Confirmation visuelle obligatoire avant tout envoi d'e-mail.

---

## 4. Architecture de l'interface WPF (Disposition Fresh & Care, 100 % XAML natif)

```text
+------------------------------------------------------------------------------------+
| [Sidebar #09283C]  | [Topbar #FFFFFF · 72px]           [Licence] [+ Nouveau dépôt] |
|                    |---------------------------------------------------------------|
|  (Logo F&C)        |  MARDI 7 DÉCEMBRE 2026 · YAOUNDÉ                              |
|  FRESH & CARE      |  Vue d'ensemble               [Rapport Z] [+ Enreg. dépôt]    |
|  GESTION PRESSING  |                                                               |
|                    |  [Clients: 42] [Tickets: 18] [Prêts: 9] [Impayés: 45 000 F]   |
|  > Dashboard       |                                                               |
|  > Clients         |  [01 Enregistrer]  -->  [02 Suivre atelier]  -->  [03 Client] |
|  > Tickets/Atelier |                                                               |
|  > Recherche Photo |  +-----------------------------+  +------------------------+  |
|  > Livraisons      |  | Tickets récents (DataGrid)  |  | Caisse espèces         |  |
|  > Réclamations    |  | CMD-2026-0042 | Awa | 5000F |  | Solde : 125 000 FCFA   |  |
|  > Machines/Stocks |  | CMD-2026-0041 | Pro | 0 F   |  | [Entrée/Sortie + Motif]|  |
|  > Grille tarif.   |  +-----------------------------+  +------------------------+  |
|  > Rapports Z      |  +-----------------------------+  +------------------------+  |
|  > Vérif QR Code   |  | Encaissements 7 jours       |  | Alertes (Retards/Stock)|  |
|  > Employés/Audit  |  +-----------------------------+  +------------------------+  |
|                    |                                                               |
|  [Avatar · Rôle]   |                                        [ (N) Naya · 🎙 Aide ] |
|  [Déconnexion]     |                                                               |
+------------------------------------------------------------------------------------+
```

### Choix des types C# (`class` / `record` / `enum`) & Exceptions métier
- **`abstract class` / `class`** : `Personne`, `Client`, `ClientParticulier`, `ClientProfessionnel`, `Employe`, `ArticlePressing`, `VetementCourant`, `TextileDelicat`, `LingeMaison`, `Commande`, `Livraison`, `Incident`, `Machine`, `Consommable`, `Licence`.
- **`record`** : `Adresse`, `Paiement`, `MouvementCaisse`, `JournalAudit`, `TarifReference`, `DescriptionVisuelle`, `IntentionVocale`, `ResultatRecherchePhoto`.
- **Exceptions métier** : `LicenceExpireeException`, `CleLicenceInvalideException`, `AuthentificationException`, `AccesRefuseException`, `ClientIntrouvableException`, `SuppressionClientImpossibleException`, `CommandeIntrouvableException`, `CommandeInvalideException`, `TransitionEtatInvalideException`, `PaiementInvalideException`, `RetraitImpossibleException`, `StockInsuffisantException`, `QrCodeFalsifieException`.

---

## 5. Plan de tests unitaires (xUnit — 26 tests cibles)

| Domaine | Exemples de cas de test (`[Fact]` & `[Theory]`) | Nb |
| :--- | :--- | :---: |
| **Articles & Polymorphisme** | Calcul `VetementCourant`, `TextileDelicat` (coeff.), `LingeMaison` (min 1 kg), refus valeurs négatives. | 4 |
| **Clients & Remises** | `ClientParticulier` (points/remise 10 %), `ClientProfessionnel` (remise négociée, crédit sous/hors plafond). | 4 |
| **Cycle atelier, Qualité & Incidents** | Express +30 %/24 h, transitions valides/interdites, cintre obligatoire pour `Prete`, renvoi en reprise qualité créant un `Incident`. | 6 |
| **Caisse, Paiements & Stocks** | Paiement espèces vs Mobile Money (impact tiroir espèces), mouvement caisse, refus retrait impayé, sortie stock consommable & alerte. | 5 |
| **Sécurité (BCrypt, HMAC, Licence, Audit)** | Hash BCrypt + blocage 5 échecs, détection QR falsifié (HMAC), expiration essai serveur, ajout `JournalAudit`. | 4 |
| **LINQ & IA Hybride Naya** | Filtrage retards & Rapport Z LINQ, bascule automatique Gemini → Local en cas de perte réseau. | 3 |

---

## 6. Arborescence cible de la solution Visual Studio 2026

```text
FreshCare/
├── .gitignore                          # Exclut bin/, obj/, appsettings.local.json
├── README.md
├── FreshCare.sln
├── docs/
│   ├── 01_Cahier_des_Charges.md
│   ├── 02_Analyse_et_Conception_UML.md
│   └── 03_Modelisation_Technique_et_Tests.md
├── database/
│   └── freshcare_schema.sql            # Script SQL 14 tables pour XAMPP
├── src/
│   ├── FreshCare.Core/                 # Modèle (4 piliers POO), Interfaces, Exceptions, Services
│   ├── FreshCare.Infrastructure/       # EF Core MySQL (XAMPP), QuestPDF, QRCoder, MailKit, IA Naya
│   └── FreshCare.App/                  # Interface WPF (.NET 10, XAML + MVVM) — Zéro HTML
│       ├── Assets/                     # Logo Fresh & Care, icônes
│       ├── Themes/                     # Palette Fresh & Care (#09283C, #D6AA50, #F4F7FA)
│       ├── ViewModels/                 # MVVM (MainViewModel, DashboardViewModel, OrdersViewModel...)
│       └── Views/                      # LoginWindow.xaml, MainWindow.xaml, DashboardView.xaml...
└── tests/
    └── FreshCare.Tests/                # Suite de 26 tests unitaires xUnit
```
