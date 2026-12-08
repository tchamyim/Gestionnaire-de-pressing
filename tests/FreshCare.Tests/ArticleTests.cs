using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Articles;

namespace FreshCare.Tests;

public class ArticleTests
{
    [Theory]
    [InlineData(1, 1000, 1000)]
    [InlineData(3, 1200, 3600)]
    [InlineData(5, 800, 4000)]
    public void VetementCourant_CalculerMontant_RetourneQuantiteFoisPrixUnitaire(
        int quantite, decimal prixUnitaire, decimal attendu)
    {
        var article = new VetementCourant
        {
            Code = "CHEM-01",
            Designation = "Chemise",
            Quantite = quantite,
            PrixUnitaire = prixUnitaire
        };

        Assert.Equal(CategorieArticle.Courant, article.Categorie);
        Assert.Equal(attendu, article.CalculerMontant());
    }

    [Fact]
    public void TextileDelicat_CalculerMontant_AppliqueCoefficientDelicat()
    {
        var costume = new TextileDelicat
        {
            Code = "COST-01",
            Designation = "Costume 2 pièces",
            Quantite = 2,
            PrixBase = 4000m,
            Matiere = "Laine"
        };

        // Coefficient par défaut = 1.25 -> 2 * 4000 * 1.25 = 10 000 FCFA
        Assert.Equal(1.25m, costume.CoefficientDelicat);
        Assert.Equal(10000m, costume.CalculerMontant());

        costume.CoefficientDelicat = 1.50m;
        Assert.Equal(12000m, costume.CalculerMontant());
    }

    [Theory]
    [InlineData(0.35, 1500, 1500)]   // Minimum 1 kg appliqué
    [InlineData(1.00, 1500, 1500)]
    [InlineData(2.50, 1200, 3000)]
    public void LingeMaison_CalculerMontant_AppliqueMinimumUnKilogramme(
        decimal poidsKg, decimal prixAuKg, decimal attendu)
    {
        var couette = new LingeMaison
        {
            Code = "COUE-01",
            Designation = "Couette",
            PoidsKg = poidsKg,
            PrixAuKg = prixAuKg
        };

        Assert.Equal(CategorieArticle.Maison, couette.Categorie);
        Assert.Equal(attendu, couette.CalculerMontant());
    }

    [Fact]
    public void Articles_ValeursNegativesOuNulles_LeventArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new VetementCourant
        {
            Code = "CHEM-01",
            Designation = "Chemise",
            Quantite = 0,
            PrixUnitaire = 1000m
        });

        Assert.Throws<ArgumentOutOfRangeException>(() => new VetementCourant
        {
            Code = "CHEM-01",
            Designation = "Chemise",
            Quantite = 1,
            PrixUnitaire = -500m
        });

        Assert.Throws<ArgumentOutOfRangeException>(() => new TextileDelicat
        {
            Code = "ROBE-01",
            Designation = "Robe",
            PrixBase = 3500m,
            CoefficientDelicat = 0m
        });

        Assert.Throws<ArgumentOutOfRangeException>(() => new LingeMaison
        {
            Code = "RIDE-01",
            Designation = "Rideaux",
            PoidsKg = -1m,
            PrixAuKg = 1200m
        });
    }
}
