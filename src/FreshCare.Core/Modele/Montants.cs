// [T4.1] Junior — Module 4 (outil partagé par la caisse, les PDF et le dashboard)
using System.Globalization;

namespace FreshCare.Core.Modele;

/// <summary>Affichage et saisie des montants en FCFA (le FCFA n'a pas de centimes en pratique).</summary>
public static class Montants
{
    // Espace insécable : « 15 000 FCFA » ne sera jamais coupé en fin de ligne.
    private const string Espace = "\u00A0";

    private static readonly NumberFormatInfo FormatFcfa = new()
    {
        NumberGroupSeparator = Espace,
        NumberDecimalSeparator = ",",
        NumberGroupSizes = [3]
    };

    // C# 14 — membres d'extension : on ajoute des propriétés au type decimal
    // sans le modifier. Exemple : paiement.Montant.EnFcfa
    extension(decimal montant)
    {
        /// <summary>15000m → « 15 000 FCFA » ; 1562.5m → « 1 562,5 FCFA ».</summary>
        public string EnFcfa => montant.ToString("#,##0.##", FormatFcfa) + Espace + "FCFA";

        /// <summary>Version courte pour les graphiques : 15000 → « 15k », 1250000 → « 1,3M ».</summary>
        public string EnFcfaCourt => montant switch
        {
            >= 1_000_000m => (montant / 1_000_000m).ToString("0.#", FormatFcfa) + "M",
            >= 1_000m => (montant / 1_000m).ToString("0.#", FormatFcfa) + "k",
            _ => montant.ToString("0", FormatFcfa)
        };
    }

    /// <summary>
    /// Lit une saisie (« 15000 », « 15 000 », « 1562,5 », « 15000 FCFA ») avec TryParse : ne plante jamais.
    /// Renvoie false si la saisie est vide, négative, illisible ou démesurée.
    /// </summary>
    public static bool TryLire(string? saisie, out decimal montant)
    {
        montant = 0m;
        if (string.IsNullOrWhiteSpace(saisie))
        {
            return false;
        }

        string texte = saisie.Replace("FCFA", "", StringComparison.OrdinalIgnoreCase);
        texte = string.Concat(texte.Where(c => !char.IsWhiteSpace(c))).Replace(',', '.');

        return decimal.TryParse(texte, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out montant)
               && montant <= 1_000_000_000m;
    }
}
