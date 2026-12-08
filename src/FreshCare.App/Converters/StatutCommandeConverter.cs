using System.Globalization;
using System.Windows.Data;
using FreshCare.Core.Modele;

namespace FreshCare.App.Converters;

public sealed class StatutCommandeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is not StatutCommande statut ? "Inconnu" : statut switch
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

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
