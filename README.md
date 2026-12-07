# Fresh & Care — Application Complète de Gestion de Pressing (C# 14 / .NET 10 / WPF / MySQL XAMPP)

> *« Le soin du linge, en toute simplicité. »*

Projet de groupe (**5 étudiants**) réalisé dans le cadre du cours de **Programmation C#** — **KEYCE Informatique & Intelligence Artificielle** (Bachelor 2, Semestre 1, 2026-2027).

## Choix techniques (100 % conformes aux consignes du cours)
- **Interface 100 % Desktop native** : **WPF (.NET 10, XAML + MVVM)** reproduisant l'identité officielle **Fresh & Care** (*aucun fichier HTML, aucun ASP.NET Core MVC, aucun Blazor, aucun WebView2*).
- **Base de données centrale partagée** : **MySQL / MariaDB via XAMPP** sur réseau local (`freshcare_db`, 14 tables) — synchronisation temps réel entre tous les postes du groupe.
- **4 piliers de la POO** : Encapsulation, Abstraction, Héritage, Polymorphisme + Interfaces + Architecture en 4 couches + **26 tests unitaires xUnit**.
- **Métier complet** : Clients (Particuliers & Pros), Employés/RBAC, Dépôts + Webcam, Suivi atelier + **Contrôle qualité & reprises**, **Réclamations & Incidents**, Collectes & Livraisons, Caisse espèces/électronique + **Rapport Z**, Machines & Consommables.
- **Sécurité & Innovation** : Factures/Reçus **PDF (QuestPDF)** avec **QR Code signé HMAC-SHA256**, envoi **e-mail (MailKit)**, **Licence & essai limité** vérifiés côté serveur MySQL, **Journal d'audit**, et **IA Hybride Naya** (Commande vocale + Recherche par photo en bascule automatique **Local ↔ Google Gemini**).

## Documentation du projet
- **[Dossier Complet en PDF](./Dossier_Conception_Fresh_And_Care.pdf)** *(Cahier des Charges + UML + Modélisation MySQL & Tests)*
- [01 — Cahier des Charges Détaillé](./docs/01_Cahier_des_Charges.md)
- [02 — Analyse et Conception UML](./docs/02_Analyse_et_Conception_UML.md)
- [03 — Modélisation Technique, BDD MySQL et Tests](./docs/03_Modelisation_Technique_et_Tests.md)
