using System.Net;
using System.Net.Mail;
using FreshCare.Core.Modele.Interfaces;
using FreshCare.Infrastructure.Configuration;

namespace FreshCare.Infrastructure.Notifications;

public sealed class SmtpNotificateurEmail(FreshCareConfiguration configuration) : INotificateurEmail
{
    public async Task EnvoyerFactureAsync(string emailDestinataire, string numeroCommande, string nomClient, string cheminPdf)
    {
        if (!File.Exists(cheminPdf))
            throw new FileNotFoundException("La facture PDF est introuvable.", cheminPdf);
        using var pieceJointe = new Attachment(cheminPdf);
        await EnvoyerAsync(emailDestinataire, $"Facture Fresh & Care — {numeroCommande}",
            $"Bonjour {nomClient},\r\n\r\nVeuillez trouver votre facture pour la commande {numeroCommande} en pièce jointe.\r\n\r\nFresh & Care", pieceJointe)
            .ConfigureAwait(false);
    }

    public Task EnvoyerNotificationPreteAsync(string emailDestinataire, string numeroCommande, string nomClient, string? emplacementCintre)
    {
        var cintre = string.IsNullOrWhiteSpace(emplacementCintre) ? "" : $" Votre article se trouve à l'emplacement {emplacementCintre}.";
        return EnvoyerAsync(emailDestinataire, $"Votre commande {numeroCommande} est prête",
            $"Bonjour {nomClient},\r\n\r\nVotre linge est prêt à être récupéré.{cintre}\r\n\r\nFresh & Care");
    }

    private async Task EnvoyerAsync(string destinataire, string objet, string texte, Attachment? pieceJointe = null)
    {
        if (string.IsNullOrWhiteSpace(configuration.HoteSmtp) ||
            string.IsNullOrWhiteSpace(configuration.EmailSmtp) ||
            string.IsNullOrWhiteSpace(configuration.MotDePasseSmtp) ||
            configuration.MotDePasseSmtp.Contains("REMPLACER", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Configurez Smtp.Host, Smtp.Email et Smtp.AppPassword dans appsettings.local.json avant d'envoyer un e-mail.");

        using var message = new MailMessage
        {
            From = new MailAddress(configuration.EmailSmtp, "Fresh & Care"),
            Subject = objet,
            Body = texte,
            IsBodyHtml = false
        };
        message.To.Add(new MailAddress(destinataire));
        if (pieceJointe is not null)
            message.Attachments.Add(pieceJointe);
        using var client = new SmtpClient(configuration.HoteSmtp, configuration.PortSmtp)
        {
            EnableSsl = configuration.SmtpTls,
            Credentials = new NetworkCredential(configuration.EmailSmtp, configuration.MotDePasseSmtp),
            Timeout = 15_000
        };
        await client.SendMailAsync(message).ConfigureAwait(false);
    }
}
