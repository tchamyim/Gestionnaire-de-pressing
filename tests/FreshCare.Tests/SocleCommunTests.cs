using FreshCare.Core.Modele;

namespace FreshCare.Tests;

public class SocleCommunTests
{
    private sealed class PersonneTest : Personne
    {
        public override string ObtenirNomComplet() => Nom.ToUpperInvariant();
    }

    [Fact]
    public void Adresse_ToString_InclutQuartierVilleEtRepere()
    {
        var adr = new Adresse("Rue 1204", "Bastos", "Yaoundé", "Face pharmacie");
        Assert.Equal("Rue 1204, Bastos, Yaoundé (Face pharmacie)", adr.ToString());
    }

    [Fact]
    public void Personne_NomVide_LeveArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new PersonneTest
        {
            Nom = "   ",
            Telephone = "699000000"
        });
    }

    [Fact]
    public async Task RepositoryMemoire_AjoutEtRechercheParId_Fonctionne()
    {
        var repo = new RepositoryMemoire<PersonneTest>(p => p.Id, (p, id) => p.Id = id);
        var personne = new PersonneTest { Nom = "  Awa Ndiaye  ", Telephone = "677112233" };

        var id = await repo.AjouterAsync(personne);
        var relu = await repo.ObtenirParIdAsync(id);

        Assert.NotNull(relu);
        Assert.Equal("Awa Ndiaye", relu.Nom);
        Assert.Equal("AWA NDIAYE", relu.ObtenirNomComplet());
    }
}
