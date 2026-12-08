// [T4.5] Junior — Module 4 : réglages SMTP (lus dans appsettings.local.json, section « Smtp »)
using System.Text.Json;

namespace FreshCare.Infrastructure.Email;

/// <summary>
/// Réglages du serveur d'envoi. Pour Gmail : activer la validation en 2 étapes puis créer un
/// « mot de passe d'application » (16 lettres) — jamais le vrai mot de passe du compte.
/// C'est une classe (et pas un record) pour que ToString() n'affiche jamais le mot de passe.
/// </summary>
public sealed class ParametresSmtp
{
    public string Hote { get; init; } = "smtp.gmail.com";

    /// <summary>587 = STARTTLS (recommandé). 465 = TLS direct.</summary>
    public int Port { get; init; } = 587;

    public string Utilisateur { get; init; } = "";

    public string MotDePasse { get; init; } = "";

    /// <summary>Adresse d'expédition ; si vide, on utilise <see cref="Utilisateur"/>.</summary>
    public string ExpediteurAdresse { get; init; } = "";

    public string ExpediteurNom { get; init; } = "Fresh & Care";

    /// <summary>Au-delà, l'envoi est abandonné proprement (pas d'écran figé).</summary>
    public int DelaiMaxSecondes { get; init; } = 20;

    public bool EstConfigure =>
        !string.IsNullOrWhiteSpace(Hote) && !string.IsNullOrWhiteSpace(Utilisateur) && !string.IsNullOrWhiteSpace(MotDePasse);

    public string AdresseExpediteur => string.IsNullOrWhiteSpace(ExpediteurAdresse) ? Utilisateur : ExpediteurAdresse;

    /// <summary>Lit la section « Smtp » ; renvoie des réglages vides (non configurés) si elle est absente.</summary>
    public static ParametresSmtp DepuisConfiguration(string? cheminFichier = null)
    {
        JsonElement? section = ConfigurationLocale.LireSection("Smtp", cheminFichier);
        if (section is not { ValueKind: JsonValueKind.Object } contenu)
        {
            return new ParametresSmtp();
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return contenu.Deserialize<ParametresSmtp>(options) ?? new ParametresSmtp();
    }
}
