namespace FreshCare.Core.Modele;

/// <summary>
/// Rôles disponibles dans Fresh &amp; Care (contrôle d'accès RBAC).
/// </summary>
public enum RoleEmploye
{
    Admin,
    Reception,
    Atelier,
    Livreur
}

/// <summary>
/// Catégories d'articles correspondant à la hiérarchie polymorphe ArticlePressing.
/// </summary>
public enum CategorieArticle
{
    Courant,
    Delicat,
    Maison
}

/// <summary>
/// Prestations de traitement textile proposées par le pressing.
/// </summary>
public enum TypeTraitement
{
    LavageSimple,
    LavageRepassage,
    NettoyageASec,
    Blanchiment,
    RepassageSeul,
    DetachageSpecial
}

/// <summary>
/// Cycle de vie strict d'une commande (incluant le contrôle qualité).
/// </summary>
public enum StatutCommande
{
    Deposee,
    EnLavage,
    EnBlanchiment,
    EnSechage,
    EnRepassage,
    ControleQualite,
    Prete,
    EnLivraison,
    Livree,
    Annulee
}

/// <summary>
/// Modes de paiement acceptés au comptoir ou à la livraison.
/// </summary>
public enum ModePaiement
{
    Especes,
    MobileMoney,
    CarteBancaire,
    Virement
}

/// <summary>
/// État financier calculé d'une commande.
/// </summary>
public enum StatutPaiement
{
    NonPayee,
    PartiellementPayee,
    Soldee
}

/// <summary>
/// Mode de restitution choisi au dépôt.
/// </summary>
public enum ModeRestitution
{
    Comptoir,
    Livraison
}

/// <summary>
/// Type de mouvement manuel du tiroir espèces.
/// </summary>
public enum TypeMouvementCaisse
{
    Entree,
    Sortie
}

/// <summary>
/// Type de mission confiée à un livreur.
/// </summary>
public enum TypeMissionLivraison
{
    Collecte,
    Livraison
}

/// <summary>
/// Statut d'avancement d'une mission de collecte ou de livraison.
/// </summary>
public enum StatutLivraison
{
    Planifiee,
    EnCours,
    Livree,
    EchecClientAbsent
}

/// <summary>
/// Catégories de réclamations et d'incidents atelier/livraison.
/// </summary>
public enum CategorieIncident
{
    TachePersistante,
    VetementAbime,
    Retard,
    RepriseQualite,
    ErreurLivraison,
    Autre
}

/// <summary>
/// Statut de traitement d'un incident ou d'une réclamation.
/// </summary>
public enum StatutIncident
{
    Ouvert,
    EnCours,
    Resolu
}

/// <summary>
/// Types d'équipements du parc matériel.
/// </summary>
public enum TypeMachine
{
    Laveuse,
    Sechoir,
    Presse,
    Detacheuse
}

/// <summary>
/// État opérationnel d'une machine de la laverie.
/// </summary>
public enum EtatMachine
{
    Disponible,
    EnMarche,
    EnMaintenance,
    EnPanne
}

/// <summary>Type d'un mouvement de consommable.</summary>
public enum TypeMouvementConsommable
{
    Entree,
    Sortie
}
