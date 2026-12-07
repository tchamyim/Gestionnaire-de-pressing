# Cahier des Charges Détaillé — Application de Gestion de Pressing (« Fresh & Care »)

| Champ | Valeur |
| :--- | :--- |
| **Intitulé du projet** | **Fresh & Care** — Système intégré et sécurisé de gestion de pressing / blanchisserie |
| **Identité & Slogan** | *« Le soin du linge, en toute simplicité. »* · *« Le soin du linge, avec rigueur. »* (Yaoundé) |
| **Établissement** | KEYCE Informatique & Intelligence Artificielle |
| **Formation** | Bachelor 2 — Semestre 1 (Année académique 2026-2027) |
| **Cours** | Programmation C# (C# 14 · .NET 10 LTS · Visual Studio 2026 · **WPF XAML natif**) |
| **Enseignant** | Evaris Fomekong |
| **Équipe projet** | Groupe de **5 étudiants** *(répartition des tâches à définir après validation du CDC)* |
| **Version du document** | 3.0 — Version unifiée Fresh & Care (100 % C# Desktop WPF · Zéro HTML/Web) |
| **Date** | Décembre 2026 |

---

## 1. Contexte, problématique et objectifs

### 1.1 Contexte métier
Une laverie / pressing professionnel comme **Fresh & Care** gère quotidiennement plusieurs activités critiques : l'accueil comptoir, l'inspection des vêtements, le suivi de production en atelier (lavage, blanchiment, séchage, repassage, **contrôle qualité**, mise sur cintre), les missions de collecte et livraison, la gestion du parc machines et des consommables, la caisse (tiroir espèces + paiements électroniques), les réclamations/incidents et la relation client.

Sans logiciel centralisé et fiable :
- Les vêtements peuvent être **perdus, confondus ou endommagés** sans preuve visuelle de leur état initial au dépôt.
- Les différents postes (accueil, atelier, contrôle qualité, livraison, direction) manquent d'une **vision partagée en temps réel**.
- Les calculs tarifaires (express, textiles délicats, remises fidélité ou comptes professionnels) et la tenue du tiroir-caisse espèces exposent à des erreurs financières.
- Les reçus papier sont **facilement falsifiables** et n'offrent aucune preuve d'authenticité.
- Il est impossible d'auditer précisément qui a encaissé, validé un contrôle qualité, annulé une commande ou modifié un tarif.

### 1.2 Objectifs du projet
Concevoir et développer **Fresh & Care**, une **application de bureau 100 % native C# 14 / .NET 10 LTS en WPF (XAML + MVVM)** — *sans aucun fichier HTML, sans ASP.NET Core MVC, sans Blazor et sans WebView2* — connectée à une **base de données MySQL centrale unique (XAMPP sur le réseau local)** permettant à tous les postes du groupe de travailler simultanément selon leur rôle.

Les objectifs clés sont :
1. **Centralisation temps réel (contrainte académique)** : une seule base de données MySQL centrale (`freshcare_db` sous XAMPP) ; toute écriture sur un poste est immédiatement visible sur les autres postes autorisés.
2. **Identité et ergonomie Fresh & Care en WPF natif** : conservation intégrale de l'identité validée par le groupe (nom *Fresh & Care*, logo, slogan, palette bleu marine `#09283C` & or `#D6AA50`, barre latérale fixe, topbar, 4 cartes KPI, panneau Caisse, assistant vocal **Naya** flottant en bas à droite).
3. **Gestion complète d'une vraie laverie** : clients (Particuliers & Pros), employés/rôles, machines & consommables, grille tarifaire, dépôts, suivi atelier avec **contrôle qualité**, collectes & livraisons, **réclamations & incidents**, caisse espèces/électronique + Z de caisse et tableau de bord LINQ.
4. **Traçabilité visuelle & anti-litige** : capture photo webcam de chaque vêtement au dépôt et **recherche de vêtement par photo** (IA hybride) pour connaître instantanément sa commande, son client et son étape actuelle.
5. **Facturation sécurisée** : génération de factures et reçus de paiement en **PDF** avec **QR Code signé cryptographiquement (HMAC-SHA256)**, vérificateur anti-falsification et envoi par **e-mail (SMTP)**.
6. **Protection commerciale** : système de **licence par clé d'activation** avec **essai gratuit limité** (quelques minutes pour la démonstration) contrôlé côté serveur MySQL.
7. **Sécurité & Audit** : hachage **BCrypt**, verrouillage anti-brute-force, contrôle d'accès par rôle (**RBAC**) et **journal d'audit** en ajout seul.
8. **Assistante IA hybride Naya (Local ↔ Google Gemini)** : **commande vocale** et **recherche par photo**, avec bascule automatique entre le moteur local hors-ligne et l'API Google Gemini en ligne.
9. **Excellence POO** : respect strict des **4 piliers de la POO** (Encapsulation, Abstraction, Héritage, Polymorphisme), architecture en 4 couches et **tests unitaires xUnit (≥ 10 tests, cible 26 tests)**.

---

## 2. Étude approfondie du domaine métier

### 2.1 Parcours complet du linge chez Fresh & Care
1. **Accueil & Identification** : recherche du client (téléphone, nom ou raison sociale) ou création de fiche (Particulier ou Professionnel) avec préférences de lavage.
2. **Réception, Inspection & Capture visuelle** : ajout des articles, choix du service/traitement, saisie des réserves éventuelles (tache ancienne, bouton manquant, déchirure), **capture photo webcam** et indexation visuelle automatique.
3. **Tarification, Paiement & Facture** : calcul exact en `decimal`, encaissement éventuel d'un acompte, génération de la **facture PDF avec QR Code HMAC-SHA256** et envoi par **e-mail**.
4. **Production en atelier & Contrôle qualité** :
   - `Deposee` → `EnLavage` → `EnBlanchiment` *(optionnel)* → `EnSechage` → `EnRepassage` → **`ControleQualite`** → `Prete` *(+ attribution obligatoire d'un **numéro de cintre / emplacement**, ex. `RACK-A12`)*.
   - Si le contrôle qualité détecte un défaut, l'article/commande est **renvoyé en reprise** (`EnLavage` ou `EnRepassage`) avec création automatique d'une note d'incident.
   - Notification e-mail automatique dès que la commande est `Prete`.
5. **Retrait comptoir OU Collecte / Livraison** :
   - *Retrait comptoir* : contrôle du QR Code / ticket, encaissement du solde si requis, remise (`Livree`).
   - *Livraison* : planification (lieu, date, créneau horaire, livreur assigné, pièces à livrer), passage à `EnLivraison`, puis `Livree` (avec preuve/commentaire).
6. **Caisse, Incidents & Pilotage** : suivi du tiroir espèces (entrées/sorties manuelles), Z de caisse journalier, suivi des réclamations/incidents, maintenance machines, alertes stocks et consultation du journal d'audit.

### 2.2 Acteurs et matrice des droits d'accès (RBAC)

| Fonctionnalité / Module | Administrateur / Gérant | Réceptionniste / Caissier | Agent d'atelier / Qualité | Livreur |
| :--- | :---: | :---: | :---: | :---: |
| Connexion / Déconnexion / Profil | Oui | Oui | Oui | Oui |
| Activation & Gestion de licence | **Oui** | Non | Non | Non |
| Gestion des employés & rôles | **Oui** | Non | Non | Non |
| Gestion des clients (CRUD + historique) | Oui | **Oui** | Lecture seule | Coordonnées livraison |
| Gestion catalogue services & grille tarifaire | **Oui** | Lecture seule | Non | Non |
| Prise de dépôt + Capture photo webcam | Oui | **Oui** | Non | Non |
| File atelier (Lavage, Blanchiment, Séchage, Repassage, Contrôle qualité, Prêt + Cintre) | Oui | Lecture seule | **Oui** | Lecture seule |
| Recherche de vêtement par photo (IA) | Oui | Oui | **Oui** | Non |
| Collectes & Livraisons (planification & suivi) | Oui | **Oui** | Non | Lecture + Mise à jour statut |
| Encaissement paiements, Reçus PDF/QR & Mouvements caisse | Oui | **Oui** | Non | Encaissement solde livraison |
| Réclamations & Incidents (création & résolution) | **Oui** | Création / Suivi | Signalement reprise | Signalement absence/litige |
| Annulation de commande | **Oui** | Non | Non | Non |
| Vérification authenticité QR Code | Oui | **Oui** | Non | **Oui** |
| Envoi d'e-mails (Factures / Notifications) | Oui | **Oui** | Auto au passage « Prête » | Non |
| Gestion Matériels (Machines) & Consommables | **Oui** | Non | Signalement panne / conso | Non |
| Assistante vocale Naya (selon droits du rôle) | Oui | **Oui** | **Oui** | Non |
| Tableau de bord financier & Rapport Z de caisse | **Oui** | Rapport Z perso | Non | Non |
| Consultation du Journal d'audit | **Oui** | Non | Non | Non |

---

## 3. Spécification exhaustive des besoins fonctionnels

### Module 1 — Licence logicielle et mode essai (`BF-01`)
- **BF-01.1** : Session d'essai gratuit limitée (par défaut **10 minutes** pour la démo, paramétrable) créée et horodatée côté **serveur MySQL** (`NOW()`).
- **BF-01.2** : Affichage du temps restant dans la barre supérieure ; verrouillage complet sur la fenêtre d'activation à expiration.
- **BF-01.3** : Activation par clé signée (`FCARE-XXXX-XXXX-XXXX`) vérifiée cryptographiquement et contrôlée en base (`licences` : statut, expiration, quota de postes).

### Module 2 — Authentification, rôles et journal d'audit (`BF-02`)
- **BF-02.1** : Écran d'accueil/connexion en 2 colonnes (*Fresh & Care*) vérifiant identifiant, mot de passe haché **BCrypt** et statut actif.
- **BF-02.2** : Verrouillage temporaire du compte (15 min) après **5 tentatives échouées** consécutives.
- **BF-02.3** : Filtrage dynamique du menu latéral et des actions métier selon le rôle connecté.
- **BF-02.4 (Journal d'audit)** : enregistrement automatique en ajout seul (`INSERT` uniquement) de toutes les opérations sensibles (`LOGIN_OK`, `LOGIN_ECHEC`, `CREATION_COMMANDE`, `CHANGEMENT_STATUT`, `REPRISE_QUALITE`, `PAIEMENT`, `MOUVEMENT_CAISSE`, `ANNULATION`, `INCIDENT`, `MODIF_TARIF`, `MODIF_EMPLOYE`, `VERIF_QRCODE`, `ACTION_NAYA`, `ACTIVATION_LICENCE`).

### Module 3 — Gestion des clients (`BF-03`)
- **BF-03.1** : CRUD complet des clients **Particuliers** (nom, prénom, téléphone, WhatsApp, e-mail, adresse, préférences de lavage, points de fidélité) et **Professionnels** (raison sociale, contact, téléphone, e-mail, adresse, NIU, taux de remise négocié, plafond de crédit).
- **BF-03.2** : Recherche instantanée par nom, raison sociale, téléphone ou e-mail.
- **BF-03.3** : Fiche client complète : historique des dépôts, total dépensé, solde impayé, incidents associés et points de fidélité.

### Module 4 — Gestion des employés (`BF-04`)
- **BF-04.1** : Gestion nominative des employés (matricule, nom, prénom, téléphone, e-mail, login, mot de passe haché, rôle, date d'embauche, statut Actif/Inactif).
- **BF-04.2** : Réinitialisation de mot de passe par l'administrateur et désactivation sans perte d'historique d'audit.

### Module 5 — Gestion du matériel (machines) et des consommables (`BF-05`)
- **BF-05.1** : Inventaire et suivi d'état des machines (`Laveuse`, `Sechoir`, `Presse`, `Detacheuse`) : `Disponible`, `EnMarche`, `EnMaintenance`, `EnPanne`, date de dernière maintenance.
- **BF-05.2** : Stock de consommables (lessive, javel/blanchissant, détachant, cintres, housses, étiquettes) avec entrées/sorties et alerte automatique lorsque `QuantiteStock <= SeuilAlerte`.

### Module 6 — Catalogue des services et grille tarifaire (`BF-06`)
- **BF-06.1** : 3 catégories d'articles (hiérarchie POO) :
  - **Vêtement courant** (chemise, pantalon, t-shirt, jupe…) : tarif fixe unitaire.
  - **Textile délicat** (costume, robe de soirée, soie, laine…) : tarif de base × coefficient délicat.
  - **Linge de maison** (couette, drap, rideau, tapis…) : tarif au kg (minimum 1 kg).
- **BF-06.2** : Prestations : `LavageSimple`, `LavageRepassage`, `NettoyageASec`, `Blanchiment`, `RepassageSeul`, `DetachageSpecial`.
- **BF-06.3** : Tarifs en **FCFA** (`decimal`), modifiables uniquement par le Gérant (modifications auditées).

### Module 7 — Prise de dépôt (Commandes) et capture photo webcam (`BF-07`)
- **BF-07.1** : Création de dépôt avec numéro unique (`CMD-AAAA-NNNN`), sélection client (avec affichage de ses préférences de lavage) et ajout d'articles polymorphes.
- **BF-07.2** : Saisie des **réserves / défauts préexistants** (tache, bouton manquant, déchirure) sur chaque article.
- **BF-07.3 (Capture photo webcam)** : aperçu webcam live intégré en WPF pour capturer **1 à 2 photos compressées (JPEG)** par vêtement (ou import fichier image).
- **BF-07.4 (Indexation visuelle hybride)** : calcul local immédiat d'une signature couleur/forme + description structurée par **Gemini Vision** (si connecté).
- **BF-07.5** : Option **Normal (48 h)** ou **Express (24 h, +30 %)**, mode **Retrait comptoir** ou **Livraison**, calcul temps réel exact en `decimal`.

### Module 8 — Suivi d'atelier, Contrôle qualité et Recherche par photo (`BF-08`)
- **BF-08.1** : Workflow complet : `Deposee` → `EnLavage` → `EnBlanchiment` *(optionnel)* → `EnSechage` → `EnRepassage` → **`ControleQualite`** → `Prete` → `EnLivraison` → `Livree`.
- **BF-08.2 (Contrôle qualité & Reprise)** : l'agent qualité valide la commande vers `Prete` (en saisissant obligatoirement le **numéro d'emplacement/cintre**, ex. `A-14`) OU la **renvoie en reprise** (`EnLavage`/`EnRepassage`) avec motif.
- **BF-08.3 (Recherche de vêtement par photo — Hybride)** : capture webcam ou import image → comparaison avec les articles non livrés en base centrale → affichage du **Top 3** (photo de dépôt, score, client, n° commande, étape actuelle, n° cintre).

### Module 9 — Collectes et Livraisons (`BF-09`)
- **BF-09.1** : Planification des missions de **collecte** (ramassage chez client) et **livraison** (restitution) : adresse/quartier/repère, date, créneau horaire, livreur assigné, pièces concernées.
- **BF-09.2** : Vue Livreur dédiée : tournée du jour triée par heure, reste à encaisser, mise à jour du statut (`Planifiee` → `EnCours` → `Livree` ou `EchecClientAbsent`) avec preuve/commentaire.

### Module 10 — Caisse, Paiements, PDF/QR Code sécurisé, E-mail et Rapport Z (`BF-10`)
- **BF-10.1 (Paiements multi-modes & Tiroir espèces)** : enregistrement des paiements (`Espèces`, `Mobile Money`, `Carte bancaire`, `Virement`) + **mouvements manuels de caisse** (entrées/sorties espèces avec motif). Les paiements électroniques réduisent l'impayé sans modifier le solde espèces du tiroir.
- **BF-10.2 (Factures & Reçus PDF)** : génération PDF (**QuestPDF**) aux couleurs *Fresh & Care* (logo, détails, réserves, acomptes, solde, **QR Code sécurisé**).
- **BF-10.3 (QR Code HMAC-SHA256 & Vérificateur)** : signature cryptographique empêchant toute falsification ; écran `Vérifier QR Code` contrôlant la signature + l'état réel en base MySQL.
- **BF-10.4 (E-mail SMTP)** : envoi asynchrone (`MailKit`) de la facture PDF et des notifications de disponibilité (« Commande prête »).
- **BF-10.5 (Rapport Z de caisse)** : clôture journalière ventilée par mode de paiement, mouvements espèces et caissier (export PDF).

### Module 11 — Réclamations et Incidents (`BF-11`)
- **BF-11.1** : Enregistrer un incident lié à une commande ou un article (catégorie : *Tache persistante, Vêtement abîmé, Retard, Reprise qualité, Erreur livraison, Autre*), description, statut (`Ouvert`, `EnCours`, `Resolu`) et résolution.
- **BF-11.2** : Alerte sur le tableau de bord tant que des incidents restent ouverts.

### Module 12 — Assistante vocale Naya (IA Hybride Local ↔ Gemini) (`BF-12`)
- **BF-12.1** : Panneau flottant **Naya** en bas à droite (design *Fresh & Care* en XAML natif) avec bouton micro 🎙, zone de saisie rapide et réponse vocale TTS optionnelle.
- **BF-12.2 (Actions supportées)** : vérifier l'état d'une commande (*« Vérifie si la commande de [Client] est prête »*), envoyer un e-mail de disponibilité (*« Envoie un mail à [Client] pour lui dire que son linge est prêt »* avec confirmation obligatoire), consulter les retards ou le chiffre d'affaires du jour.
- **BF-12.3 (Bascule hybride automatique)** : moteur local Windows (`System.Speech`) ↔ **Google Gemini API** (`NAudio`) en cas d'échec ou de phrase naturelle, et inversement si hors-ligne.

### Module 13 — Tableau de bord et statistiques LINQ (`BF-13`)
- **BF-13.1** : 4 cartes KPI (*Clients actifs, Tickets en cours, Articles prêts, Impayés clients*), tickets récents, encart Caisse espèces + mouvements rapides, aperçu grille tarifaire, graphique des encaissements 7 jours, répartition des étapes atelier et panneau Alertes (retards, incidents ouverts, stocks bas, machines en panne).

---

## 4. Charte graphique et disposition de l'interface (WPF Natif — Identité Fresh & Care)

L'application reproduit fidèlement la maquette validée par le groupe (**Fresh & Care**), développée **100 % en WPF (XAML)** sans aucun fichier HTML :

- **Palette officielle** :
  - Bleu marine profond (Sidebar & En-têtes) : `#09283C` / `#10344B`
  - Or / Doré (Logo, badges express, accents) : `#D6AA50`
  - Bleu clair (Liens, focus, boutons secondaires) : `#2F78A8` / `#EAF4FB`
  - Fond principal : `#F4F7FA` · Cartes : `#FFFFFF` (bordure `#E5EBF0`, coins arrondis `10px`)
  - Statuts : Vert `#2B8B6D` (Prêt / Soldé) · Rouge `#B74D4D` (Retard / Alerte / Impayé)
- **Structure des écrans** :
  1. **Écran d'accueil & Connexion (`LoginWindow.xaml`)** : disposition 2 colonnes (Hero gauche bleu marine avec logo *Fresh & Care* + slogan ; droite avec choix *Espace Administrateur / Équipe*, formulaire de connexion et statut de licence).
  2. **Fenêtre principale (`MainWindow.xaml`)** :
     - **Sidebar fixe gauche (250 px, `#09283C`)** : logo *Fresh & Care*, menu vertical filtré selon le rôle, pastille utilisateur + Déconnexion en bas.
     - **Topbar blanche (72 px)** : titre de la vue active, indicateur licence, bouton principal **`+ Nouveau dépôt`**.
     - **Zone centrale (`ContentControl` MVVM)** : charge dynamiquement chaque vue (`DashboardView`, `ClientsView`, `OrdersView`, `PhotoSearchView`, `DeliveriesView`, `IncidentsView`, `InventoryMachinesView`, `TariffsView`, `FinanceZView`, `EmployeesView`, `AuditView`, `QrVerifyView`).
     - **Widget flottant Naya (bas droite)** : bouton rond/pilule ouvrant le panneau vocal **Naya**.

---

## 5. Catalogue complet des règles de gestion (RG)

| Code | Règle de gestion |
| :--- | :--- |
| **RG-01** | Toute commande contient **au moins 1 article** et est rattachée à un client existant. |
| **RG-02** | Numéro de commande unique auto-généré au format `CMD-AAAA-NNNN`. |
| **RG-03** | Tous les calculs monétaires utilisent exclusivement `decimal` (devise : FCFA). |
| **RG-04** | Un `ClientParticulier` gagne 10 points par commande livrée ; dès **100 points**, remise automatique de **10 %**. Il doit solder sa commande avant retrait/livraison. |
| **RG-05** | Un `ClientProfessionnel` bénéficie d'une remise négociée (0 à 25 %) et peut retirer/être livré à crédit tant que `EncoursClient <= PlafondCredit`. |
| **RG-06** | Le mode **Express** fixe le délai à **24 h** (vs **48 h** Normal) avec majoration **+30 %** sur le sous-total. |
| **RG-07** | `TextileDelicat` applique un coefficient multiplicateur (défaut `1,25`) ; `LingeMaison` est facturé `max(1 kg, PoidsKg) × PrixAuKg`. |
| **RG-08** | Transitions d'état strictes ; toute transition non prévue lève `TransitionEtatInvalideException`. |
| **RG-09** | Le passage de `ControleQualite` à `Prete` exige un **numéro de cintre/emplacement** non vide ; un rejet qualité renvoie vers `EnLavage` ou `EnRepassage` avec création d'un incident. |
| **RG-10** | Annulation autorisée uniquement depuis `Deposee` et réservée au rôle **Administrateur / Gérant**. |
| **RG-11** | Impossible de supprimer un client ayant une commande en cours ou un solde impayé. |
| **RG-12** | Un paiement doit vérifier `0 < Montant <= ResteAPayer`. Seuls les paiements `Especes` et les `MouvementCaisse` impactent le solde espèces du tiroir. |
| **RG-13** | Une commande est **en retard** si `DateTime.Now > DateRetraitPrevue` et son statut n'est ni `Livree` ni `Annulee`. |
| **RG-14** | Photos webcam compressées (≤ 1024 px, JPEG ~80 %) avant stockage sur le dossier partagé LAN. |
| **RG-15** | Toute facture ou reçu PDF embarque un QR code signé **HMAC-SHA256**, vérifiable contre la base MySQL. |
| **RG-16** | Essai gratuit horodaté par `NOW()` du serveur MySQL (anti-triche horloge locale). |
| **RG-17** | Clé de licence révoquée, expirée ou dépassant `MaxPostes` refusée. |
| **RG-18** | Mots de passe hachés **BCrypt** ; blocage 15 min après 5 échecs consécutifs. |
| **RG-19** | `JournalAudit` en ajout seul (aucune modification ni suppression possible). |
| **RG-20** | Toute action vocale Naya qui envoie un e-mail ou modifie des données demande une confirmation visuelle. |
| **RG-21** | Sortie de consommable refusée si stock insuffisant ; alerte automatique si `QuantiteStock <= SeuilAlerte`. |
| **RG-22** | Mission de livraison/collecte requiert une adresse, une date/créneau valide et un livreur actif. |

---

## 6. Contraintes techniques, sécurité et phasage

- **Plateforme** : **C# 14**, **.NET 10 (LTS)**, **WPF (XAML + MVVM)**, Visual Studio 2026. **Strictement aucune application web, aucun Blazor, aucun HTML/WebView2.**
- **Base de données centrale** : **MySQL / MariaDB via XAMPP** sur le PC serveur du LAN (port `3306`), accessible par les 5 postes du groupe via Entity Framework Core (`Pomelo.EntityFrameworkCore.MySql`) ou `MySqlConnector` derrière `IRepository<T>`.
- **Packages NuGet** : `QuestPDF`, `QRCoder`, `MailKit`, `BCrypt.Net-Next`, `OpenCvSharp4`, `NAudio`, `System.Speech`, `xUnit`.
- **Exigences cours KEYCE** : 4 piliers POO démontrés, architecture 4 couches, validation complète des saisies, exceptions personnalisées, **≥ 10 tests unitaires xUnit** (objectif **26 tests**), dépôt GitHub propre sans secrets (`appsettings.local.json` dans `.gitignore`).

| Phase | Périmètre | Critère de validation |
| :--- | :--- | :--- |
| **Phase 0 — Conception** | CDC V3 Fresh & Care (PDF), UML complet, schéma SQL MySQL XAMPP. | Validation par le groupe de 5 et le professeur. |
| **Phase 1 — Noyau V1** | Modèle POO (4 piliers), BDD MySQL XAMPP LAN, Auth/RBAC, Audit, Interface WPF *Fresh & Care* (Sidebar, Dashboard, Clients, Dépôts, Atelier + Qualité, Livraisons, Incidents, Caisse/Z, Machines/Stocks), Tests xUnit. | 2 PC connectés au même XAMPP synchronisés en temps réel + 26 tests xUnit verts. |
| **Phase 2 — Sécurité & Docs (V2)** | Factures/Reçus PDF (QuestPDF) + QR Code HMAC-SHA256 + Vérificateur, Envoi e-mail (MailKit), Licence & essai minuté côté serveur. | Falsification QR rejetée ; verrouillage automatique à fin d'essai. |
| **Phase 3 — Webcam & IA Naya (V3)** | Capture photo webcam au dépôt, Recherche vêtement par photo (Local ↔ Gemini Vision), Assistante vocale **Naya** (Local ↔ Gemini Audio). | Démonstration en ligne et hors-ligne (bascule automatique). |
| **Phase 4 — Recette & Soutenance** | Recette multi-rôles, jeu de données Yaoundé, préparation démo 10 min. | Chaque membre maîtrise et explique sa partie du code. |
