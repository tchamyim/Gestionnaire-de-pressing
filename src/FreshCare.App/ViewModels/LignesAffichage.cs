// [T4.7] Junior — Module 4 : lignes « prêtes à afficher » pour les écrans WPF
// Le ViewModel prépare textes et couleurs : la vue XAML se contente d'afficher (Binding).
using FreshCare.Core.Modele;

namespace FreshCare.App.ViewModels;

/// <summary>Une barre du graphique « Encaissements des 7 derniers jours ».</summary>
public sealed record BarreJour(string Jour, string Date, string MontantCourt, double Hauteur, string Infobulle, bool EstAujourdhui);

/// <summary>Une barre de progression « Atelier : répartition par étape ».</summary>
public sealed record EtapeAtelierLigne(string Libelle, int Nombre, double Pourcentage)
{
    public string Texte => $"{Nombre} ({Pourcentage:0} %)";
}

/// <summary>Une ligne du tableau « Tickets récents ».</summary>
public sealed record TicketLigne(
    int CommandeId,
    string Numero,
    string Client,
    string Depot,
    string Statut,
    string BadgeFond,
    string BadgeTexte,
    string Total,
    string Reste,
    bool EstExpress,
    bool PeutEncaisser);

/// <summary>Une alerte (retard, incident, stock, machine) avec son icône et sa couleur.</summary>
public sealed record AlerteLigne(string Glyphe, string Couleur, string Fond, string Titre, string Detail);

/// <summary>Une ligne de l'aperçu de la grille tarifaire.</summary>
public sealed record TarifLigne(string Designation, string Categorie, string Prix);

/// <summary>Un mouvement de caisse (entrée/sortie) ou une ligne de mode de paiement.</summary>
public sealed record MouvementLigne(string Heure, string Libelle, string Motif, string Montant, string Couleur);

/// <summary>Ligne « mode de paiement » du rapport Z.</summary>
public sealed record LigneModeZ(string Mode, int Nombre, string Montant, string Part);

/// <summary>Choix d'un mode de paiement dans la fenêtre d'encaissement.</summary>
public sealed record OptionModePaiement(ModePaiement Mode, string Libelle, string Aide);

/// <summary>Couleurs des badges de statut (fond, texte) — charte Fresh &amp; Care.</summary>
public static class CouleursStatut
{
    public static (string Fond, string Texte) Pour(StatutCommande statut) => statut switch
    {
        StatutCommande.Prete => ("#E7F5EC", "#2E9E5B"),
        StatutCommande.EnLivraison => ("#FBF3E1", "#8A5A00"),
        StatutCommande.Livree => ("#EEF1F4", "#6B7A89"),
        StatutCommande.Annulee => ("#FDECEC", "#B23B3B"),
        _ => ("#EAF4FB", "#2F78A8") // encore à l'atelier
    };
}
