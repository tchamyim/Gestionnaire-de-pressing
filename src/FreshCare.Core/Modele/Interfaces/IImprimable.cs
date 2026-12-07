namespace FreshCare.Core.Modele.Interfaces;

/// <summary>
/// Contrat pour tout objet métier pouvant produire un résumé textuel imprimable / exportable.
/// </summary>
public interface IImprimable
{
    string GenererResumeTexte();
}
