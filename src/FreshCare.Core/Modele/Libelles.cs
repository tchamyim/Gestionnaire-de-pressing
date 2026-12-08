// [T4.1] Junior — Module 4 (libellés français affichés à l'écran et dans les PDF)
using System.Text;

namespace FreshCare.Core.Modele;

/// <summary>
/// Libellés lisibles des énumérations grâce aux membres d'extension de C# 14.
/// Exemple : <c>paiement.Mode.Libelle</c> donne « Mobile Money ».
/// </summary>
public static class Libelles
{
    extension(ModePaiement mode)
    {
        public string Libelle => mode switch
        {
            ModePaiement.Especes => "Espèces",
            ModePaiement.MobileMoney => "Mobile Money",
            ModePaiement.CarteBancaire => "Carte bancaire",
            ModePaiement.Virement => "Virement",
            _ => mode.ToString()
        };
    }

    extension(StatutCommande statut)
    {
        public string Libelle => statut switch
        {
            StatutCommande.Deposee => "Déposée",
            StatutCommande.EnLavage => "En lavage",
            StatutCommande.EnBlanchiment => "En blanchiment",
            StatutCommande.EnSechage => "En séchage",
            StatutCommande.EnRepassage => "En repassage",
            StatutCommande.ControleQualite => "Contrôle qualité",
            StatutCommande.Prete => "Prête",
            StatutCommande.EnLivraison => "En livraison",
            StatutCommande.Livree => "Livrée",
            StatutCommande.Annulee => "Annulée",
            _ => statut.ToString()
        };

        /// <summary>Vrai tant que le linge est dans l'atelier (de « Déposée » à « Contrôle qualité »).</summary>
        public bool EstEnAtelier => statut is StatutCommande.Deposee or StatutCommande.EnLavage
            or StatutCommande.EnBlanchiment or StatutCommande.EnSechage
            or StatutCommande.EnRepassage or StatutCommande.ControleQualite;

        /// <summary>Commande close : livrée ou annulée.</summary>
        public bool EstTerminee => statut is StatutCommande.Livree or StatutCommande.Annulee;
    }

    extension(TypeMouvementCaisse type)
    {
        public string Libelle => type == TypeMouvementCaisse.Entree ? "Entrée" : "Sortie";
    }

    extension(TypeTraitement traitement)
    {
        /// <summary>« NettoyageASec » → « Nettoyage a sec » (générique : ne dépend pas des valeurs de l'enum).</summary>
        public string Libelle => Humaniser(traitement.ToString());
    }

    private static string Humaniser(string nom)
    {
        var texte = new StringBuilder(nom.Length + 8);
        for (int i = 0; i < nom.Length; i++)
        {
            char c = nom[i];
            if (i > 0 && char.IsUpper(c))
            {
                texte.Append(' ').Append(char.ToLowerInvariant(c));
            }
            else
            {
                texte.Append(c);
            }
        }

        return texte.ToString();
    }
}
