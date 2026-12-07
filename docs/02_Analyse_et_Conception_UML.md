# Analyse et Conception UML Complète — Fresh & Care

Ce document présente l'ensemble des diagrammes **UML** du projet **Fresh & Care** (*« Le soin du linge, en toute simplicité. »*), conçu en **C# 14 / .NET 10 LTS / WPF (XAML + MVVM)** avec une base de données centrale **MySQL (XAMPP)**, les **4 piliers de la POO**, la sécurité (BCrypt, HMAC-SHA256, Licence, Audit) et l'assistante IA hybride **Naya**.

---

## 1. Diagramme de cas d'utilisation (Use Case)

```mermaid
flowchart LR
    Admin(["Administrateur / Gérant"])
    Rec(["Réceptionniste / Caissier"])
    Atel(["Agent d'atelier / Qualité"])
    Liv(["Livreur"])

    Admin -.->|hérite des droits| Rec

    subgraph System["Système Fresh & Care (WPF .NET 10 + MySQL XAMPP)"]
        UC0["UC-00 : Activer / Vérifier la licence"]
        UC1["UC-01 : S'authentifier (RBAC)"]
        UC2["UC-02 : Gérer les clients\n(Particuliers & Pros)"]
        UC3["UC-03 : Enregistrer un dépôt\n+ Capture photo webcam"]
        UC4["UC-04 : Générer facture PDF\n+ QR Code HMAC"]
        UC5["UC-05 : Envoyer facture / alerte\npar e-mail (SMTP)"]
        UC6["UC-06 : Encaisser paiement,\nMouvements caisse & Rapport Z"]
        UC7["UC-07 : Vérifier authenticité\nd'un QR Code"]
        UC8["UC-08 : Suivre atelier & Contrôle qualité\n(Lavage → Blanch. → Séch. → Repass. → Qualité → Prêt)"]
        UC9["UC-09 : Rechercher un vêtement\npar photo (IA hybride)"]
        UC10["UC-10 : Planifier & suivre\ncollectes / livraisons"]
        UC11["UC-11 : Gérer réclamations\n& incidents"]
        UC12["UC-12 : Utiliser Naya (Vocal IA\nhybride Local ↔ Gemini)"]
        UC13["UC-13 : Gérer employés, tarifs,\nmachines & consommables"]
        UC14["UC-14 : Consulter Dashboard LINQ\n& Journal d'audit"]
        UC15["UC-15 : Annuler une commande"]
    end

    Admin --> UC0
    Admin --> UC13
    Admin --> UC14
    Admin --> UC15

    Rec --> UC1
    Rec --> UC2
    Rec --> UC3
    Rec --> UC6
    Rec --> UC7
    Rec --> UC10
    Rec --> UC11
    Rec --> UC12

    Atel --> UC1
    Atel --> UC8
    Atel --> UC9
    Atel --> UC11
    Atel --> UC12

    Liv --> UC1
    Liv --> UC10
    Liv --> UC7

    UC3 -.->|include| UC4
    UC4 -.->|extend| UC5
    UC3 -.->|extend| UC6
    UC8 -.->|extend| UC5
    UC8 -.->|extend| UC11
```

### Fiches descriptives des cas d'utilisation critiques

#### UC-00 & UC-01 : Contrôle de licence et authentification
- **Acteurs** : Tous les employés (Activation réservée à l'Administrateur).
- **Scénario nominal** :
  1. Au lancement, `LicenceService` interroge MySQL (`SELECT NOW()`) pour contrôler la licence ou le temps d'essai restant.
  2. `LoginWindow` (2 colonnes *Fresh & Care*) vérifie le login, le hash **BCrypt** et le statut actif.
  3. Enregistrement `LOGIN_OK` dans `JournalAudit` et ouverture de `MainWindow` avec la sidebar filtrée selon le rôle.
- **Exceptions** : Essai expiré → verrouillage sur `LicenceWindow`. 5 échecs consécutifs → compte verrouillé 15 min + `LOGIN_ECHEC`.

#### UC-03 : Enregistrer un dépôt avec capture photo webcam
- **Acteur** : Réceptionniste / Gérant.
- **Scénario nominal** :
  1. Sélection ou création du client (affichage de ses préférences de lavage).
  2. Ajout des articles (`VetementCourant`, `TextileDelicat`, `LingeMaison`) avec traitement et réserves constatées.
  3. Capture photo via flux webcam WPF (ou import image) → compression JPEG + signature locale + description Gemini Vision (si connecté).
  4. Choix `Normal` (48 h) / `Express` (24 h, +30 %) et mode `Comptoir` / `Livraison`.
  5. Sauvegarde en base MySQL, génération de la facture PDF avec QR Code HMAC-SHA256, envoi e-mail optionnel et trace d'audit.

#### UC-08 : Contrôle qualité et mise sur cintre
- **Acteur** : Agent d'atelier / Qualité.
- **Scénario nominal** :
  1. La commande arrive à l'étape `ControleQualite` après le repassage.
  2. Si l'inspection est conforme : l'agent saisit le **numéro de cintre / emplacement** (ex. `A-14`) et passe la commande à `Prete` (envoi d'e-mail au client).
  3. Si un défaut subsiste (tache, faux pli) : l'agent déclenche **Renvoyer en reprise** (`EnLavage` ou `EnRepassage`), ce qui crée automatiquement un `Incident` lié à la commande.

#### UC-09 & UC-12 : Recherche par photo et Assistante vocale Naya (IA Hybride)
- **Acteurs** : Réceptionniste / Agent d'atelier / Gérant.
- **Scénario nominal** :
  - **Recherche photo** : capture webcam → `ServiceVisionHybride` compare avec les articles non livrés (Gemini Vision en ligne, bascule automatique sur `MoteurVisionLocal` hors-ligne) → affiche le **Top 3** (Client, N° ticket, Statut exact, Cintre).
  - **Naya (Vocal)** : clic sur le widget flottant Naya en bas à droite → micro (`System.Speech` local ↔ `Gemini Audio` cloud) → exécution de l'action (vérification de commande, envoi d'e-mail après confirmation visuelle, KPI du jour) + trace `ACTION_NAYA` dans l'audit.

---

## 2. Diagrammes de classes UML

### 2.1 Diagramme de classes — Domaine Métier (4 piliers POO)

```mermaid
classDiagram
    direction TB

    class Personne {
        <<abstract>>
        +Id : int
        +Nom : string
        +Telephone : string
        +Email : string?
        +ObtenirNomComplet() string*
    }

    class Adresse {
        <<record>>
        +Rue : string
        +Quartier : string
        +Ville : string
        +Repere : string?
    }

    class Client {
        <<abstract>>
        +WhatsApp : string?
        +Adresse : Adresse
        +PreferencesLavage : string?
        +DateInscription : DateTime
        +CalculerTauxRemise() decimal*
        +PeutRetirerACredit(encoursTotal : decimal) bool
    }

    class ClientParticulier {
        +Prenom : string
        +PointsFidelite : int
        +AjouterPoints(points : int) void
        +CalculerTauxRemise() decimal
        +ObtenirNomComplet() string
    }

    class ClientProfessionnel {
        +RaisonSociale : string
        +NumeroContribuable : string
        +TauxRemiseNegocie : decimal
        +PlafondCredit : decimal
        +CalculerTauxRemise() decimal
        +PeutRetirerACredit(encoursTotal : decimal) bool
        +ObtenirNomComplet() string
    }

    class Employe {
        +Matricule : string
        +Prenom : string
        +Login : string
        -MotDePasseHash : string
        +Role : RoleEmploye
        +EstActif : bool
        +TentativesEchouees : int
        +VerrouilleJusqua : DateTime?
        +VerifierMotDePasse(clair : string) bool
        +ADroit(permission : string) bool
        +ObtenirNomComplet() string
    }

    class IFacturable {
        <<interface>>
        +CalculerMontant() decimal
    }

    class IImprimable {
        <<interface>>
        +GenererResumeTexte() string
    }

    class ArticlePressing {
        <<abstract>>
        +Id : int
        +Code : string
        +Designation : string
        +Traitement : TypeTraitement
        +Couleur : string?
        +Observations : string?
        +CalculerMontant() decimal*
    }

    class VetementCourant {
        +Quantite : int
        +PrixUnitaire : decimal
        +CalculerMontant() decimal
    }

    class TextileDelicat {
        +Quantite : int
        +PrixBase : decimal
        +CoefficientDelicat : decimal
        +Matiere : string
        +CalculerMontant() decimal
    }

    class LingeMaison {
        +PoidsKg : decimal
        +PrixAuKg : decimal
        +CalculerMontant() decimal
    }

    class PhotoArticle {
        +Id : int
        +CheminFichier : string
        +SignatureLocale : string
        +DescriptionIA : string?
        +DateCapture : DateTime
    }

    class Commande {
        +Id : int
        +Numero : string
        +ClientId : int
        +EmployeCreateurId : int
        +DateDepot : DateTime
        +DateRetraitPrevue : DateTime
        +DateRetraitEffectif : DateTime?
        +EstExpress : bool
        +ModeRestitution : ModeRestitution
        +FraisLivraison : decimal
        +EmplacementCintre : string?
        +Statut : StatutCommande
        +TauxRemiseApplique : decimal
        +SignatureQrHmac : string
        +SousTotal : decimal
        +MajorationExpress : decimal
        +MontantRemise : decimal
        +MontantTotal : decimal
        +MontantPaye : decimal
        +ResteAPayer : decimal
        +EstEnRetard : bool
        +ChangerStatut(nouveau : StatutCommande, cintre : string?) void
        +EnregistrerPaiement(p : Paiement) void
        +CalculerMontant() decimal
        +GenererResumeTexte() string
    }

    class Paiement {
        <<record>>
        +Id : int
        +CommandeId : int
        +EmployeId : int
        +DatePaiement : DateTime
        +Montant : decimal
        +Mode : ModePaiement
        +SignatureQrHmac : string
    }

    class MouvementCaisse {
        <<record>>
        +Id : int
        +EmployeId : int
        +DateMouvement : DateTime
        +Type : TypeMouvementCaisse
        +Montant : decimal
        +Motif : string
    }

    class Livraison {
        +Id : int
        +CommandeId : int?
        +ClientId : int
        +LivreurId : int
        +TypeMission : TypeMissionLivraison
        +AdresseLivraison : Adresse
        +DateLivraisonPrevue : DateTime
        +CreneauHoraire : string
        +Statut : StatutLivraison
        +DateLivraisonEffective : DateTime?
        +PreuveOuCommentaire : string?
    }

    class Incident {
        +Id : int
        +CommandeId : int
        +ArticleId : int?
        +EmployeId : int
        +Categorie : CategorieIncident
        +Description : string
        +Statut : StatutIncident
        +Resolution : string?
        +DateCreation : DateTime
        +DateResolution : DateTime?
    }

    class Machine {
        +Id : int
        +Reference : string
        +Nom : string
        +Type : TypeMachine
        +CapaciteKg : decimal
        +Etat : EtatMachine
        +DateDerniereMaintenance : DateTime?
    }

    class Consommable {
        +Id : int
        +Nom : string
        +Unite : string
        +QuantiteStock : decimal
        +SeuilAlerte : decimal
        +EstEnAlerte : bool
        +EntrerStock(qte : decimal) void
        +SortirStock(qte : decimal) void
    }

    class Licence {
        +Id : int
        +CleActivation : string
        +EmpreinteInstallation : string
        +EstEssai : bool
        +DateDebut : DateTime
        +DateExpiration : DateTime
        +MaxPostes : int
        +EstRevoquee : bool
        +EstValide(maintenantServeur : DateTime) bool
    }

    class JournalAudit {
        <<record>>
        +Id : long
        +DateAction : DateTime
        +EmployeId : int?
        +NomPoste : string
        +TypeAction : string
        +Details : string
    }

    Personne <|-- Client
    Personne <|-- Employe
    Client <|-- ClientParticulier
    Client <|-- ClientProfessionnel
    Client *-- "1" Adresse

    IFacturable <|.. ArticlePressing
    ArticlePressing <|-- VetementCourant
    ArticlePressing <|-- TextileDelicat
    ArticlePressing <|-- LingeMaison
    ArticlePressing "1" *-- "0..*" PhotoArticle

    IFacturable <|.. Commande
    IImprimable <|.. Commande
    Client "1" <-- "0..*" Commande
    Employe "1" <-- "0..*" Commande : cree par
    Commande "1" *-- "1..*" ArticlePressing
    Commande "1" *-- "0..*" Paiement
    Commande "1" <-- "0..*" Incident : genere
    Commande "0..1" <-- "0..1" Livraison
    Employe "1" <-- "0..*" Livraison : assigne a
    Employe "1" <-- "0..*" MouvementCaisse : saisit
    Employe "0..1" <-- "0..*" JournalAudit : trace
```

### 2.2 Diagramme de classes — Interfaces, Services et IA Hybride (Naya)

```mermaid
classDiagram
    direction TB

    class IRepository~T~ {
        <<interface>>
        +ObtenirParIdAsync(id : int) Task~T?~
        +ListerToutAsync() Task~List~T~~
        +AjouterAsync(entite : T) Task
        +MettreAJourAsync(entite : T) Task
        +SupprimerAsync(id : int) Task
    }

    class IServicePdfQr {
        <<interface>>
        +GenererSignatureHmac(payload : string) string
        +VerifierSignatureHmac(payload : string, sig : string) bool
        +GenererFacturePdfAsync(cmd : Commande, client : Client, chemin : string) Task~string~
        +GenererRecuPaiementPdfAsync(cmd : Commande, p : Paiement, chemin : string) Task~string~
        +GenererRapportZPdfAsync(rapport : RapportCaisseZ, chemin : string) Task~string~
    }

    class INotificateurEmail {
        <<interface>>
        +EnvoyerFactureAsync(email : string, cmd : Commande, cheminPdf : string) Task
        +EnvoyerNotificationPreteAsync(email : string, cmd : Commande) Task
    }

    class IServiceVision {
        <<interface>>
        +AnalyserVetementAsync(imageBytes : byte[]) Task~DescriptionVisuelle~
        +RechercherParPhotoAsync(imageBytes : byte[], candidats : List~ArticlePressing~) Task~List~ResultatRecherchePhoto~~
    }

    class IServiceVocalNaya {
        <<interface>>
        +InterpreterCommandeVocaleAsync(audioBytes : byte[]?, texteLocal : string?) Task~IntentionVocale~
        +Parler(texte : string) void
    }

    class ServiceVisionHybride {
        -moteurLocal : MoteurVisionLocal
        -moteurGemini : MoteurGeminiCloud
        +AnalyserVetementAsync(imageBytes : byte[]) Task~DescriptionVisuelle~
        +RechercherParPhotoAsync(imageBytes : byte[], candidats : List~ArticlePressing~) Task~List~ResultatRecherchePhoto~~
    }

    class ServiceVocalNayaHybride {
        -moteurLocal : MoteurVocalWindows
        -moteurGemini : MoteurGeminiCloud
        +InterpreterCommandeVocaleAsync(audioBytes : byte[]?, texteLocal : string?) Task~IntentionVocale~
        +Parler(texte : string) void
    }

    class MoteurVisionLocal {
        +CalculerHistogrammeCouleur(imageBytes : byte[]) string
        +ComparerSignatures(sigA : string, sigB : string) double
    }

    class MoteurVocalWindows {
        +ReconnaitreGrammaireLocale() string?
        +SynthetiserVoix(texte : string) void
    }

    class MoteurGeminiCloud {
        -httpClient : HttpClient
        -apiKey : string
        +AnalyserImageGeminiAsync(imageBytes : byte[]) Task~DescriptionVisuelle~
        +InterpreterAudioGeminiAsync(audioBytes : byte[]) Task~IntentionVocale~
    }

    class PressingService {
        +CreerCommandeAsync(...) Task~Commande~
        +ChangerStatutAsync(...) Task
        +RenvoyerEnRepriseAsync(...) Task~Incident~
        +EnregistrerPaiementAsync(...) Task
        +EnregistrerMouvementCaisseAsync(...) Task
        +CalculerSoldeEspecesAsync() Task~decimal~
        +PlanifierMissionAsync(...) Task~Livraison~
        +ObtenirTableauDeBordAsync() Task~StatsTableauDeBord~
    }

    class AuthService {
        +ConnecterAsync(login : string, mdp : string) Task~Employe~
        +HacherMotDePasse(mdp : string) string
    }

    class LicenceService {
        +VerifierAccesAsync() Task~EtatLicence~
        +ActiverCleAsync(cle : string) Task
    }

    class AuditService {
        +EnregistrerAsync(employeId : int?, action : string, details : string) Task
        +RechercherLogsAsync(debut : DateTime, fin : DateTime) Task~List~JournalAudit~~
    }

    IServiceVision <|.. ServiceVisionHybride
    ServiceVisionHybride --> MoteurVisionLocal
    ServiceVisionHybride --> MoteurGeminiCloud

    IServiceVocalNaya <|.. ServiceVocalNayaHybride
    ServiceVocalNayaHybride --> MoteurVocalWindows
    ServiceVocalNayaHybride --> MoteurGeminiCloud

    PressingService --> IRepository
    PressingService --> IServicePdfQr
    PressingService --> INotificateurEmail
    PressingService --> AuditService
    AuthService --> AuditService
    LicenceService --> AuditService
```

---

## 3. Diagramme d'états-transitions (Cycle de vie avec Contrôle qualité)

```mermaid
stateDiagram-v2
    [*] --> Deposee : EnregistrerDepot() [Articles >= 1]

    Deposee --> Annulee : Annuler() [Role == Admin]
    Deposee --> EnLavage : DemarrerLavage()

    EnLavage --> EnBlanchiment : EnvoyerBlanchiment() [Si requis]
    EnLavage --> EnSechage : EnvoyerSechage()

    EnBlanchiment --> EnSechage : EnvoyerSechage()

    EnSechage --> EnRepassage : EnvoyerRepassage()
    EnSechage --> ControleQualite : EnvoyerQualite() [Sans repassage]

    EnRepassage --> ControleQualite : EnvoyerQualite()

    ControleQualite --> EnLavage : RepriseLavage() [Défaut détecté + Incident]
    ControleQualite --> EnRepassage : RepriseRepassage() [Faux pli + Incident]
    ControleQualite --> Prete : ValiderQualite(cintre) [Emplacement obligatoire]

    Prete --> EnLivraison : DemarrerLivraison() [Mode == Livraison]
    Prete --> Livree : LivrerComptoir() [Soldee OU Credit Pro OK]

    EnLivraison --> Livree : ConfirmerLivraison() [Soldee OU Credit Pro OK]
    EnLivraison --> Prete : EchecLivraison() [Client absent]

    Livree --> [*]
    Annulee --> [*]
```

---

## 4. Diagrammes de séquence

### 4.1 Démarrage : Vérification Licence serveur et Authentification

```mermaid
sequenceDiagram
    actor User as Employé
    participant App as App / LoginWindow (WPF)
    participant Lic as LicenceService
    participant Auth as AuthService
    participant Aud as AuditService
    participant DB as MySQL Central (XAMPP)

    App->>Lic: await VerifierAccesAsync()
    Lic->>DB: SELECT NOW(), licence FROM licences WHERE empreinte = @id
    DB-->>Lic: Heure serveur + état licence/essai
    alt Licence expirée ou Essai terminé
        Lic-->>App: EtatLicence.Expiree
        App-->>User: Ouvre LicenceWindow (blocage total)
    else Licence Active ou Essai valide
        Lic-->>App: EtatLicence.Valide (temps restant)
        App-->>User: Affiche LoginWindow (2 colonnes Fresh & Care)
        User->>App: Saisit login + mot de passe
        App->>Auth: await ConnecterAsync(login, mdp)
        Auth->>DB: SELECT employe WHERE login = @login
        DB-->>Auth: Employe (hash BCrypt)
        Auth->>Auth: BCrypt.Verify(mdp, hash)
        alt Mot de passe invalide
            Auth->>DB: Incrémente TentativesEchouees (blocage 15 min si >= 5)
            Auth->>Aud: EnregistrerAsync(id, "LOGIN_ECHEC", details)
            Auth-->>App: throw AuthentificationException
        else Succès
            Auth->>Aud: EnregistrerAsync(id, "LOGIN_OK", poste)
            Auth-->>App: Retourne Employe + Role
            App-->>User: Ouvre MainWindow (Sidebar filtrée par rôle)
        end
    end
```

### 4.2 Dépôt complet : Webcam + Indexation IA + MySQL + PDF/QR HMAC + E-mail

```mermaid
sequenceDiagram
    actor Rec as Réceptionniste
    participant UI as NewOrderView (WPF)
    participant Vis as ServiceVisionHybride
    participant Svc as PressingService
    participant PDF as ServicePdfQr (QuestPDF/QRCoder)
    participant Mail as NotificateurEmail (MailKit)
    participant DB as MySQL Central (XAMPP)

    Rec->>UI: Sélectionne client + ajoute articles + capture webcam
    UI->>Vis: await AnalyserVetementAsync(photoJpeg)
    Vis->>Vis: Signature locale + Gemini Vision (fallback local si KO)
    Vis-->>UI: SignatureLocale + DescriptionIA
    Rec->>UI: Clique "Enregistrer le dépôt"
    UI->>Svc: await CreerCommandeAsync(client, articles, photos, express)
    Svc->>PDF: GenererSignatureHmac(payloadCommande)
    Svc->>DB: INSERT commande, articles, photos, paiement + audit
    DB-->>Svc: Commande enregistrée (synchronisée LAN)
    Svc->>PDF: await GenererFacturePdfAsync(commande, client)
    PDF-->>Svc: Facture PDF Fresh & Care avec QR Code HMAC
    opt Client a un e-mail
        Svc->>Mail: await EnvoyerFactureAsync(client.Email, commande, pdf)
        Mail-->>Svc: E-mail envoyé
    end
    Svc-->>UI: Succès + ouverture/aperçu PDF
```

### 4.3 Recherche d'un vêtement par photo (IA Hybride Local ↔ Gemini)

```mermaid
sequenceDiagram
    actor Atel as Agent d'atelier
    participant UI as PhotoSearchView (WPF)
    participant Vis as ServiceVisionHybride
    participant Gem as MoteurGeminiCloud
    participant Loc as MoteurVisionLocal
    participant DB as MySQL Central (XAMPP)

    Atel->>UI: Présente le vêtement devant la webcam (ou importe image)
    UI->>DB: Charge articles + photos des commandes non livrées
    DB-->>UI: Liste candidats actifs
    UI->>Vis: await RechercherParPhotoAsync(photoCapture, candidats)
    Vis->>Gem: Tente comparaison sémantique/visuelle (Gemini Vision)
    alt Gemini disponible
        Gem-->>Vis: Top 3 correspondances + scores
    else Hors-ligne / Erreur / Timeout
        Vis->>Loc: Bascule automatique → ComparerSignatures(histogramme + mots-clés)
        Loc-->>Vis: Top 3 correspondances locales + scores
    end
    Vis-->>UI: Résultats classés (Client, N° Ticket, Statut, Cintre)
    UI-->>Atel: Affiche les 3 correspondances côte à côte
```

### 4.4 Commande vocale Naya (IA Hybride Local ↔ Gemini Audio)

```mermaid
sequenceDiagram
    actor User as Réceptionniste
    participant UI as NayaPanel (WPF)
    participant Voc as ServiceVocalNayaHybride
    participant Loc as MoteurVocalWindows
    participant Gem as MoteurGeminiCloud
    participant Svc as PressingService

    User->>UI: Parle à Naya : "Envoie un mail à Awa Ndiaye pour lui dire que sa commande est prête"
    UI->>Voc: await InterpreterCommandeVocaleAsync(audioBytes, texteLocal)
    Voc->>Loc: Tente reconnaissance locale (System.Speech)
    alt Phrase libre non reconnue en local
        Voc->>Gem: Bascule → Envoie audio à Gemini API (JSON strict)
        Gem-->>Voc: Intention { Action: "EnvoyerMailPrete", Client: "Awa Ndiaye" }
    else Reconnue en local
        Loc-->>Voc: Intention structurée
    end
    Voc-->>UI: Retourne IntentionVocale
    UI-->>User: Confirmation visuelle : "Envoyer e-mail 'Commande prête' à Awa Ndiaye ?"
    User->>UI: Confirme (Oui)
    UI->>Svc: await ExecuterActionVocaleAsync(intention)
    Svc-->>UI: Mail envoyé + entrée JournalAudit + réponse vocale Naya
```

---

## 5. Diagramme d'activité (Flux opérationnel complet)

```mermaid
flowchart TD
    Start((Arrivée client)) --> CheckCli{Client existant ?}
    CheckCli -- Non --> CreerCli["Créer fiche client\n(Particulier / Pro + Préférences)"]
    CheckCli -- Oui --> Inspect
    CreerCli --> Inspect["Inspecter articles + noter réserves\n+ Capturer photo webcam"]
    Inspect --> SaveCmd["Enregistrer commande en MySQL\n+ Générer PDF & QR Code HMAC"]
    SaveCmd --> SendMail1["Envoyer facture PDF par e-mail"]
    SendMail1 --> Lavage["Atelier : En lavage"]
    Lavage --> NeedBlanch{Blanchiment requis ?}
    NeedBlanch -- Oui --> Blanch["Atelier : En blanchiment"]
    NeedBlanch -- Non --> Sechage["Atelier : En séchage"]
    Blanch --> Sechage
    Sechage --> Repass["Atelier : En repassage"]
    Repass --> Qualite["Contrôle qualité"]
    Qualite --> OkQual{Conforme ?}
    OkQual -- Non --> Reprise["Créer Incident + Renvoyer en reprise"]
    Reprise --> Lavage
    OkQual -- Oui --> Prete["Saisir n° Cintre → Prête\n+ Mail automatique client"]
    Prete --> Mode{Retrait ou Livraison ?}
    Mode -- Livraison --> PlanLiv["Planifier mission livraison\n(Lieu, Créneau, Livreur)"]
    PlanLiv --> EnLiv["Livreur : En livraison"]
    EnLiv --> PayCheck
    Mode -- Comptoir --> ScanQR["Vérifier QR Code reçu"]
    ScanQR --> PayCheck{Soldée ou Crédit Pro OK ?}
    PayCheck -- Non --> Encaisser["Encaisser solde + Reçu PDF/QR"]
    Encaisser --> FinLiv["Statut : Livrée + Créditer points fidélité"]
    PayCheck -- Oui --> FinLiv
    FinLiv --> End((Fin))
```

---

## 6. Diagramme de déploiement et architecture réseau (XAMPP LAN)

```mermaid
flowchart LR
    subgraph LAN["Réseau Local Fresh & Care / Groupe de 5 (Wi-Fi / Ethernet)"]
        PC1["Poste 1 : Accueil / Caisse\nFreshCare.App (WPF .NET 10)\nWebcam + Micro Naya"]
        PC2["Poste 2 : Atelier & Qualité\nFreshCare.App (WPF .NET 10)\nWebcam recherche photo"]
        PC3["Poste 3 : Direction / Gérant\nFreshCare.App (WPF .NET 10)"]
        PC4["Poste 4 : Livraison\nFreshCare.App (WPF .NET 10)"]

        subgraph Serveur["PC Serveur (XAMPP)"]
            MySQL[("Base de données centrale\nMySQL / MariaDB :3306\nBase : freshcare_db")]
            Share["Dossier partagé LAN (SMB)\n\\\\SERVEUR\\FreshCarePhotos\\"]
        end
    end

    subgraph Cloud["Services Externes (Optionnels / Internet)"]
        Gemini["Google Gemini API\n(Vision + Audio Naya)"]
        SMTP["Serveur SMTP\n(Gmail / Brevo — MailKit)"]
    end

    PC1 --> MySQL
    PC2 --> MySQL
    PC3 --> MySQL
    PC4 --> MySQL

    PC1 --> Share
    PC2 --> Share

    PC1 -.->|si Internet OK| Gemini
    PC2 -.->|si Internet OK| Gemini
    PC1 -.->|factures PDF / alertes| SMTP
    PC2 -.->|alerte prête| SMTP
```
