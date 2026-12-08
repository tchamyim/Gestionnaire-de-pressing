// ⚠ Fichier de la liste de Josiane (T0.3) — CONTENU PROPOSÉ PAR JUNIOR (module 4).
// Utilisé par Dylan (contrôle qualité -> « commande prête ») et Dorcas (Naya).
// Si Josiane a déjà une autre signature, garder la sienne et adapter NotificateurEmailSmtp.cs.
using FreshCare.Core.Modele.Clients;

namespace FreshCare.Core.Modele.Interfaces;

/// <summary>Envoi d'e-mails aux clients. Ne lève jamais d'exception réseau : renvoie un résultat.</summary>
public interface INotificateurEmail
{
    /// <summary>Envoie la facture PDF en pièce jointe.</summary>
    Task<ResultatEnvoiEmail> EnvoyerFactureAsync(Client client, Commande commande, byte[] facturePdf,
        CancellationToken annulation = default);

    /// <summary>Prévient le client que sa commande est prête (n° de ticket + cintre).</summary>
    Task<ResultatEnvoiEmail> EnvoyerNotificationPreteAsync(Client client, Commande commande,
        CancellationToken annulation = default);

    /// <summary>Surcharge simplifiée (utilisée par Naya / Atelier) déléguant à l'envoi complet.</summary>
    Task EnvoyerNotificationPreteAsync(string emailDestinataire, string numeroCommande, string nomClient, string? emplacementCintre)
        => EnvoyerNotificationPreteAsync(
            new ClientParticulier { Nom = string.IsNullOrWhiteSpace(nomClient) ? "Client" : nomClient, Prenom = "-", Telephone = "600000000", Email = emailDestinataire },
            new Commande { Numero = numeroCommande, EmplacementCintre = emplacementCintre });
}
