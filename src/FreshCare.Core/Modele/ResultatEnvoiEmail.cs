// [T4.5] Junior — Module 4
namespace FreshCare.Core.Modele;

/// <summary>
/// Résultat d'un envoi d'e-mail. Le notificateur ne lève jamais d'exception réseau :
/// l'écran affiche simplement <see cref="Message"/> (succès en vert, échec en rouge).
/// </summary>
public sealed record ResultatEnvoiEmail(bool Succes, string Message)
{
    public static ResultatEnvoiEmail Reussi(string message) => new(true, message);

    public static ResultatEnvoiEmail Echoue(string message) => new(false, message);
}
