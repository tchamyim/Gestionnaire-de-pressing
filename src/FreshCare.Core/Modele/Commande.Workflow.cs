using FreshCare.Core.Exceptions;

namespace FreshCare.Core.Modele;

/// <summary>Règles métier du cycle d'état d'une commande.</summary>
public partial class Commande
{
    public void ChangerStatut(StatutCommande nouveau, string? numeroCintre = null, RoleEmploye? roleActeur = null)
    {
        if (nouveau == StatutCommande.Annulee)
        {
            if (Statut != StatutCommande.Deposee || roleActeur != RoleEmploye.Admin)
                throw new TransitionEtatInvalideException(Statut, nouveau);
            Statut = nouveau;
            return;
        }

        bool transitionAutorisee = (Statut, nouveau) switch
        {
            (StatutCommande.Deposee, StatutCommande.EnLavage) => true,
            (StatutCommande.EnLavage, StatutCommande.EnBlanchiment or StatutCommande.EnSechage) => true,
            (StatutCommande.EnBlanchiment, StatutCommande.EnSechage) => true,
            (StatutCommande.EnSechage, StatutCommande.EnRepassage or StatutCommande.ControleQualite) => true,
            (StatutCommande.EnRepassage, StatutCommande.ControleQualite) => true,
            (StatutCommande.ControleQualite, StatutCommande.Prete) => true,
            (StatutCommande.Prete, StatutCommande.EnLivraison) => ModeRestitution == ModeRestitution.Livraison,
            (StatutCommande.Prete, StatutCommande.Livree) => ModeRestitution == ModeRestitution.Comptoir,
            (StatutCommande.EnLivraison, StatutCommande.Livree) => ModeRestitution == ModeRestitution.Livraison,
            (StatutCommande.EnLivraison, StatutCommande.Prete) => true,
            _ => false
        };

        if (!transitionAutorisee)
            throw new TransitionEtatInvalideException(Statut, nouveau);

        if (Statut == StatutCommande.ControleQualite && nouveau == StatutCommande.Prete)
        {
            if (string.IsNullOrWhiteSpace(numeroCintre))
                throw new TransitionEtatInvalideException(Statut, nouveau);
            EmplacementCintre = numeroCintre.Trim();
        }

        if (nouveau == StatutCommande.Livree)
            DateRetraitEffective = DateTime.Now;
        Statut = nouveau;
    }

    /// <summary>Le renvoi en reprise n'est permis qu'à partir du contrôle qualité.</summary>
    public void RenvoyerEnReprise(StatutCommande etapeReprise)
    {
        if (Statut != StatutCommande.ControleQualite || etapeReprise is not (StatutCommande.EnLavage or StatutCommande.EnRepassage))
            throw new TransitionEtatInvalideException(Statut, etapeReprise);
        EmplacementCintre = null;
        Statut = etapeReprise;
    }
}
