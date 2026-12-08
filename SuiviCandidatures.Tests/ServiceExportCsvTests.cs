using System.Text;
using Microsoft.EntityFrameworkCore;
using SuiviCandidatures.Coeur.Donnees;
using SuiviCandidatures.Coeur.Modeles;
using SuiviCandidatures.Coeur.Services;
using SuiviCandidatures.Tests.Outils;

namespace SuiviCandidatures.Tests;

public sealed class ServiceExportCsvTests : IDisposable
{
    private const string LigneEnTetes =
        "Date de candidature;Entreprise;Titre de l'offre;Statut;Type de candidature;Type de contrat;Adresse;Code postal;" +
        "Ville;Sites;Références;Liens;Contacts;Commentaires";

    private readonly BaseDeDonneesTest baseDeDonnees = new();

    public void Dispose() => baseDeDonnees.Dispose();

    private async Task<byte[]> ExporterOctetsAsync()
    {
        using MemoryStream flux = new();
        await new ServiceExportCsv(baseDeDonnees).ExporterAsync(flux, TestContext.Current.CancellationToken);
        return flux.ToArray();
    }

    /// <summary>Texte exporté, sans la marque d'ordre des octets.</summary>
    private async Task<string> ExporterTexteAsync() => Encoding.UTF8.GetString((await ExporterOctetsAsync()).AsSpan(3));

    private async Task ModifierAsync(int identifiant, Action<Candidature> modification)
    {
        await using ContexteBaseDeDonnees contexte = baseDeDonnees.CreateDbContext();
        Candidature candidature = await contexte.Candidatures
            .Include(c => c.Offres)
            .Include(c => c.Adresse)
            .SingleAsync(c => c.Identifiant == identifiant, TestContext.Current.CancellationToken);
        modification(candidature);
        await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Le_fichier_commence_par_la_marque_UTF8_attendue_par_Excel()
    {
        byte[] octets = await ExporterOctetsAsync();

        Assert.Equal(Encoding.UTF8.GetPreamble(), octets[..3]);
    }

    [Fact]
    public async Task Une_base_vide_donne_seulement_la_ligne_des_en_tetes()
    {
        Assert.Equal(LigneEnTetes + "\r\n", await ExporterTexteAsync());
    }

    [Fact]
    public async Task Une_candidature_complete_tient_sur_une_ligne_avec_des_libelles_lisibles()
    {
        await baseDeDonnees.SemerCandidatureCompleteAsync();

        string[] lignes = (await ExporterTexteAsync()).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(2, lignes.Length);
        Assert.Equal(
            "01/10/2026;Acme;Développeur;En cours d'étude;À partir d'une offre;CDI;1 rue de la Paix;75002;Paris;Indeed;" +
            "REF-4521;https://exemple.fr/offres/4521;Claire Martin, Recruteuse, c.martin@acme.fr;",
            lignes[1]);
    }

    [Fact]
    public async Task Les_candidatures_sont_triees_de_la_plus_recente_a_la_plus_ancienne()
    {
        await baseDeDonnees.CreerCandidatureAsync("Ancienne", "Acme", new DateTime(2026, 9, 1));
        await baseDeDonnees.CreerCandidatureAsync("Récente", "Acme", new DateTime(2026, 11, 1));

        string texte = await ExporterTexteAsync();

        Assert.True(texte.IndexOf("Récente", StringComparison.Ordinal) < texte.IndexOf("Ancienne", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Les_points_virgules_guillemets_et_retours_a_la_ligne_sont_echappes()
    {
        int identifiant = await baseDeDonnees.CreerCandidatureAsync("Poste ; \"senior\"", "Acme");
        await ModifierAsync(identifiant, c => c.Commentaires = "Ligne 1\nLigne 2");

        string texte = await ExporterTexteAsync();

        Assert.Contains(";\"Poste ; \"\"senior\"\"\";", texte);
        Assert.EndsWith(";\"Ligne 1\nLigne 2\"\r\n", texte);
    }

    [Theory]
    [InlineData("=1+1")]
    [InlineData("+33 6 00 00 00 00")]
    [InlineData("- à rappeler")]
    [InlineData("@mention")]
    public async Task Un_texte_qui_ressemble_a_une_formule_est_neutralise(string commentaire)
    {
        int identifiant = await baseDeDonnees.CreerCandidatureAsync("Développeur", "Acme");
        await ModifierAsync(identifiant, c => c.Commentaires = commentaire);

        Assert.EndsWith($";'{commentaire}\r\n", await ExporterTexteAsync());
    }

    [Fact]
    public async Task Le_zero_initial_et_les_longs_numeros_sont_conserves_par_Excel()
    {
        int identifiant = await baseDeDonnees.SemerCandidatureCompleteAsync();
        await ModifierAsync(identifiant, c =>
        {
            c.Adresse!.CodePostal = "06000";
            c.Offres[0].Reference = "1234567890123456";
        });

        string texte = await ExporterTexteAsync();

        Assert.Contains(";\"=\"\"06000\"\"\";", texte);
        Assert.Contains(";\"=\"\"1234567890123456\"\"\";", texte);
    }
}
