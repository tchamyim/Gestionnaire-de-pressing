using System.Net.Http;
using FreshCare.Core.Modele;
using FreshCare.Core.Modele.Interfaces;
using FreshCare.Core.Services;
using FreshCare.Infrastructure.Vision;
using FreshCare.Infrastructure.Vocal;

namespace FreshCare.Tests;

public sealed class DorcasLivraisonIaTests
{
    [Fact]
    public async Task PlanifierDemarrerEtConfirmerUneLivraisonPayee()
    {
        var maintenant = new DateTime(2026, 12, 8, 8, 0, 0);
        var missions = new RepositoryMemoire<Livraison>(m => m.Id, (m, id) => m.Id = id);
        var commandes = new CommandeGatewayFactice
        {
            Etat = new EtatCommandeLivraison(25, "CMD-2026-0025", StatutCommande.Prete, 0, false, false)
        };
        var audit = new AuditLivraisonFactice();
        var service = new LivraisonService(
            missions,
            new LivreursActifsFactices(),
            commandes,
            audit,
            () => maintenant);
        var mission = new Livraison(
            clientId: 11,
            livreurId: 7,
            TypeMissionLivraison.Livraison,
            new Adresse("12 rue du Centre", "Centre", "Yaoundé"),
            maintenant.Date.AddDays(1),
            "09:00-11:00",
            commandeId: 25);

        var planifiee = await service.PlanifierMissionAsync(mission);
        await service.DemarrerMissionAsync(planifiee.Id, livreurId: 7);
        await service.ConfirmerLivraisonAsync(planifiee.Id, livreurId: 7, "Remise au client");

        Assert.Equal(StatutLivraison.Livree, planifiee.Statut);
        Assert.True(commandes.DemarrageEnregistre);
        Assert.True(commandes.ConfirmationEnregistree);
        Assert.Equal(3, audit.Evenements.Count);
        Assert.Contains("MISSION_LIVRAISON_CONFIRMEE", audit.Evenements);
    }

    [Fact]
    public async Task RecherchePhotoRevientAuMoteurLocalSiGeminiEchoue()
    {
        var service = new ServiceVisionHybride(new MoteurVisionFactice(), new GeminiVisionEnErreur());
        var candidat = new CandidatPhotoArticle(
            12, "CMD-2026-0012", "Awa", "Robe bleue", StatutCommande.Prete,
            "R-12", "robe.jpg", "signature", null);

        var resultats = await service.RechercherParPhotoAsync([1, 2, 3], [candidat]);

        Assert.Single(resultats);
        Assert.Equal(12, resultats[0].ArticleId);
        Assert.Equal("Local", resultats[0].MoteurUtilise);
    }

    [Fact]
    public async Task CommandeVocaleRevientAuTraitementLocalApresEchecGemini()
    {
        var local = new MoteurVocalFactice("rappelle-moi", "consulte la commande CMD-2026-0001");
        var service = new ServiceVocalNayaHybride(local, new GeminiAudioEnErreur());

        var intention = await service.InterpreterCommandeVocaleAsync([1, 2, 3], texteReconnuLocal: null);

        Assert.Equal("VERIFIER_COMMANDE", intention.Action);
        Assert.Equal("CMD-2026-0001", intention.NumeroCommande);
        Assert.Equal("Local", intention.MoteurUtilise);
    }

    private sealed class LivreursActifsFactices : IEmployeActiviteProvider
    {
        public Task<bool> EstLivreurActifAsync(int employeId) => Task.FromResult(employeId == 7);
    }

    private sealed class CommandeGatewayFactice : ICommandeLivraisonGateway
    {
        public EtatCommandeLivraison? Etat { get; init; }
        public bool DemarrageEnregistre { get; private set; }
        public bool ConfirmationEnregistree { get; private set; }
        public Task<EtatCommandeLivraison?> ObtenirEtatLivraisonAsync(int commandeId) => Task.FromResult(Etat);
        public Task DemarrerLivraisonAsync(Livraison mission)
        {
            DemarrageEnregistre = true;
            return Task.CompletedTask;
        }
        public Task<bool> ConfirmerLivraisonAsync(Livraison mission, DateTime dateEffective)
        {
            ConfirmationEnregistree = true;
            return Task.FromResult(true);
        }
        public Task RemettrePreteAsync(Livraison mission) => Task.CompletedTask;
    }

    private sealed class AuditLivraisonFactice : ILivraisonAuditSink
    {
        public List<string> Evenements { get; } = [];
        public Task EnregistrerAsync(int employeId, string typeAction, string details)
        {
            Evenements.Add(typeAction);
            return Task.CompletedTask;
        }
    }

    private sealed class MoteurVisionFactice : IMoteurVisionLocal
    {
        public string CalculerHistogrammeCouleur(byte[] imageJpeg) => "signature-locale";
        public double ComparerSignatures(string signatureA, string signatureB) => 0.9;
        public List<ResultatRecherchePhoto> RechercherParPhotoLocalement(byte[] photoCaptureJpeg, List<CandidatPhotoArticle> candidatsActifs)
            => candidatsActifs.Select(candidat => new ResultatRecherchePhoto(
                candidat.ArticleId, candidat.NumeroCommande, candidat.NomClient, candidat.DesignationArticle,
                candidat.StatutActuel, candidat.EmplacementCintre, candidat.CheminPhotoDepot, 0.9, "Local")).ToList();
    }

    private sealed class GeminiVisionEnErreur : IMoteurGeminiVision
    {
        public Task<string?> AnalyserVetementAsync(byte[] imageJpeg)
            => Task.FromException<string?>(new HttpRequestException("Gemini indisponible"));
        public Task<List<ResultatRecherchePhoto>> RechercherParPhotoAsync(byte[] photoCaptureJpeg, List<CandidatPhotoArticle> candidatsActifs)
            => Task.FromException<List<ResultatRecherchePhoto>>(new HttpRequestException("Gemini indisponible"));
    }

    private sealed class MoteurVocalFactice(params string[] transcriptions) : IMoteurVocalLocal
    {
        private int _index;
        public Task<string?> ReconnaitreAsync(byte[]? audioWav)
        {
            var index = Math.Min(_index++, transcriptions.Length - 1);
            return Task.FromResult<string?>(transcriptions[index]);
        }
        public void Parler(string texte) { }
    }

    private sealed class GeminiAudioEnErreur : IMoteurGeminiAudio
    {
        public Task<IntentionVocale> InterpreterAudioAsync(byte[] audioWav)
            => Task.FromException<IntentionVocale>(new HttpRequestException("Gemini indisponible"));
    }
}
