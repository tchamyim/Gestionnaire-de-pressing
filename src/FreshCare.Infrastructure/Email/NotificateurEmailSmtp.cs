// [T4.5] Junior — Module 4 : Service E-mail SMTP Asynchrone (MailKit)
using System.Diagnostics.CodeAnalysis;
using System.Net.Sockets;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Clients;
using FreshCare.Core.Modele.Interfaces;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace FreshCare.Infrastructure.Email;

/// <summary>
/// Envoie les e-mails clients via SMTP (Gmail, TLS port 587) avec MailKit, en async/await.
/// Aucune erreur réseau ne remonte jusqu'à l'écran : chaque échec devient un message clair.
/// </summary>
public sealed class NotificateurEmailSmtp(ParametresSmtp parametres) : INotificateurEmail
{
    public Task<ResultatEnvoiEmail> EnvoyerFactureAsync(Client client, Commande commande, byte[] facturePdf,
        CancellationToken annulation = default)
    {
        if (facturePdf is not { Length: > 0 })
        {
            return Task.FromResult(ResultatEnvoiEmail.Echoue("La facture PDF est vide : rien à envoyer."));
        }

        var corps = new BodyBuilder { TextBody = MessagesEmail.CorpsFacture(client, commande) };
        corps.Attachments.Add($"Facture_{commande.Numero}.pdf", facturePdf, new ContentType("application", "pdf"));

        return EnvoyerAsync(client, MessagesEmail.SujetFacture(commande), corps, annulation);
    }

    public Task<ResultatEnvoiEmail> EnvoyerNotificationPreteAsync(Client client, Commande commande,
        CancellationToken annulation = default)
    {
        var corps = new BodyBuilder { TextBody = MessagesEmail.CorpsCommandePrete(client, commande) };
        return EnvoyerAsync(client, MessagesEmail.SujetCommandePrete(commande), corps, annulation);
    }

    private async Task<ResultatEnvoiEmail> EnvoyerAsync(Client client, string sujet, BodyBuilder corps,
        CancellationToken annulation)
    {
        if (!parametres.EstConfigure)
        {
            return ResultatEnvoiEmail.Echoue(
                "Envoi d'e-mail non configuré : complétez la section \"Smtp\" de appsettings.local.json.");
        }

        if (!EstAdresseValide(client.Email, out MailboxAddress? destinataire))
        {
            return ResultatEnvoiEmail.Echoue($"{client.ObtenirNomComplet()} n'a pas d'adresse e-mail valide.");
        }

        destinataire.Name = client.ObtenirNomComplet();

        // Délai maximum (entre 5 et 120 s) : on n'attend jamais indéfiniment un serveur qui ne répond pas.
        int delaiSecondes = Math.Clamp(parametres.DelaiMaxSecondes, 5, 120);
        using var delai = CancellationTokenSource.CreateLinkedTokenSource(annulation);
        delai.CancelAfter(TimeSpan.FromSeconds(delaiSecondes));

        // 587 → STARTTLS obligatoire ; 465 → TLS dès la connexion. Jamais de mot de passe en clair.
        SecureSocketOptions securite = parametres.Port == 465
            ? SecureSocketOptions.SslOnConnect
            : SecureSocketOptions.StartTls;

        using var smtp = new SmtpClient { Timeout = delaiSecondes * 1000 };
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(parametres.ExpediteurNom, parametres.AdresseExpediteur));
            message.To.Add(destinataire);
            message.Subject = sujet;
            message.Body = corps.ToMessageBody();

            await smtp.ConnectAsync(parametres.Hote, parametres.Port, securite, delai.Token);
            await smtp.AuthenticateAsync(parametres.Utilisateur, parametres.MotDePasse, delai.Token);
            await smtp.SendAsync(message, delai.Token);
            await smtp.DisconnectAsync(true, delai.Token);
            return ResultatEnvoiEmail.Reussi($"E-mail envoyé à {destinataire.Address}.");
        }
        catch (AuthenticationException)
        {
            return ResultatEnvoiEmail.Echoue(
                "Identifiant ou mot de passe d'application SMTP refusé (Gmail : utilisez un mot de passe d'application).");
        }
        catch (SslHandshakeException)
        {
            return ResultatEnvoiEmail.Echoue("Connexion sécurisée (TLS) impossible avec le serveur SMTP.");
        }
        catch (SmtpCommandException ex)
        {
            return ResultatEnvoiEmail.Echoue($"Le serveur SMTP a refusé l'envoi ({(int)ex.StatusCode}) : {ex.Message}");
        }
        catch (ProtocolException)
        {
            return ResultatEnvoiEmail.Echoue("Le serveur SMTP a répondu de façon inattendue. Réessayez plus tard.");
        }
        catch (Exception ex) when (ex is TimeoutException || (ex is OperationCanceledException && !annulation.IsCancellationRequested))
        {
            return ResultatEnvoiEmail.Echoue(
                $"Le serveur SMTP ne répond pas (plus de {delaiSecondes} s). Vérifiez la connexion Internet.");
        }
        catch (OperationCanceledException)
        {
            return ResultatEnvoiEmail.Echoue("Envoi annulé.");
        }
        catch (SocketException)
        {
            return ResultatEnvoiEmail.Echoue("Pas de connexion Internet ou serveur SMTP injoignable.");
        }
        catch (IOException)
        {
            return ResultatEnvoiEmail.Echoue("La connexion avec le serveur SMTP a été coupée.");
        }
        catch (ServiceNotAuthenticatedException)
        {
            return ResultatEnvoiEmail.Echoue("Le serveur SMTP exige une authentification valide.");
        }
        catch (NotSupportedException)
        {
            return ResultatEnvoiEmail.Echoue("Le serveur SMTP ne propose pas de connexion sécurisée (STARTTLS) : envoi refusé.");
        }
        catch (FormatException)
        {
            return ResultatEnvoiEmail.Echoue("Adresse d'expédition invalide dans la section \"Smtp\" de appsettings.local.json.");
        }
        catch (ArgumentException)
        {
            return ResultatEnvoiEmail.Echoue("Réglages SMTP incorrects (hôte ou port) dans appsettings.local.json.");
        }
    }

    /// <summary>
    /// Adresse du type nom@domaine.ext (MimeKit seul accepte aussi « nom » sans domaine, ce qui ne sert à rien ici).
    /// </summary>
    private static bool EstAdresseValide(string? email, [NotNullWhen(true)] out MailboxAddress? adresse)
    {
        adresse = null;
        return !string.IsNullOrWhiteSpace(email)
               && MailboxAddress.TryParse(email.Trim(), out adresse)
               && adresse.Domain is { Length: > 2 } domaine
               && domaine.Contains('.')
               && !domaine.StartsWith('.') && !domaine.EndsWith('.');
    }
}
