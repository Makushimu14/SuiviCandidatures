using System.IO.Compression;
using System.Text;
using SuiviCandidatures.Coeur.Modeles;
using SuiviCandidatures.Coeur.Services;
using SuiviCandidatures.Tests.Outils;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace SuiviCandidatures.Tests;

public sealed class ServiceProfilTests : IDisposable
{
    private readonly BaseDeDonneesTest baseDeDonnees = new();
    private readonly ServiceProfil service;

    public ServiceProfilTests() => service = new ServiceProfil(baseDeDonnees);

    public void Dispose() => baseDeDonnees.Dispose();

    private static CancellationToken Jeton => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Le_profil_est_vide_au_depart_puis_reste_unique_apres_plusieurs_enregistrements()
    {
        Assert.Null((await service.ObtenirAsync(Jeton)).Prenom);

        await service.EnregistrerAsync(new ProfilCandidat { Prenom = "Alex" }, Jeton);
        await service.EnregistrerAsync(new ProfilCandidat { Prenom = " Camille ", Ville = "  " }, Jeton);

        ProfilCandidat profil = await service.ObtenirAsync(Jeton);
        Assert.Equal("Camille", profil.Prenom);
        Assert.Null(profil.Ville);
    }

    [Fact]
    public async Task Un_mail_invalide_est_refuse() =>
        await Assert.ThrowsAsync<ExceptionValidationMetier>(
            () => service.EnregistrerAsync(new ProfilCandidat { Mail = "pas-un-mail" }, Jeton));

    [Theory]
    [InlineData("", "Contenu")]
    [InlineData("Nom", "   ")]
    public async Task Un_CV_sans_nom_ou_sans_contenu_est_refuse(string nom, string contenu) =>
        await Assert.ThrowsAsync<ExceptionValidationMetier>(
            () => service.EnregistrerCurriculumVitaeAsync(new CurriculumVitae { Nom = nom, Contenu = contenu }, Jeton));

    [Fact]
    public async Task Un_CV_peut_etre_cree_modifie_puis_supprime()
    {
        await service.EnregistrerCurriculumVitaeAsync(new CurriculumVitae { Nom = "Général", Contenu = "C#" }, Jeton);
        CurriculumVitae cree = Assert.Single(await service.ListerCurriculumVitaeAsync(Jeton));

        cree.Contenu = "C# et SQL";
        await service.EnregistrerCurriculumVitaeAsync(cree, Jeton);
        Assert.Equal("C# et SQL", Assert.Single(await service.ListerCurriculumVitaeAsync(Jeton)).Contenu);

        await service.SupprimerCurriculumVitaeAsync(cree.Identifiant, Jeton);
        Assert.Empty(await service.ListerCurriculumVitaeAsync(Jeton));
    }

    [Fact]
    public async Task Les_projets_sont_sans_limite_et_leur_lien_est_complete()
    {
        for (int numero = 1; numero <= 25; numero++)
        {
            await service.EnregistrerProjetAsync(new Projet { Nom = $"Projet {numero:00}", Lien = "exemple.fr" }, Jeton);
        }

        IReadOnlyList<Projet> projets = await service.ListerProjetsAsync(Jeton);

        Assert.Equal(25, projets.Count);
        Assert.Equal("https://exemple.fr", projets[0].Lien);
    }

    [Theory]
    [InlineData("", null)]
    [InlineData("Nom", "ftp://exemple.fr")]
    public async Task Un_projet_sans_nom_ou_avec_un_lien_invalide_est_refuse(string nom, string? lien) =>
        await Assert.ThrowsAsync<ExceptionValidationMetier>(
            () => service.EnregistrerProjetAsync(new Projet { Nom = nom, Lien = lien }, Jeton));

    [Fact]
    public void Le_texte_d_un_CV_en_PDF_est_lu()
    {
        PdfDocumentBuilder constructeur = new();
        PdfDocumentBuilder.AddedFont police = constructeur.AddStandard14Font(Standard14Font.Helvetica);
        constructeur.AddPage(PageSize.A4).AddText("Developpeur .NET", 12, new PdfPoint(25, 700), police);

        using MemoryStream flux = new(constructeur.Build());

        Assert.Contains("Developpeur .NET", ExtracteurTexteDocument.Extraire(flux, "cv.PDF"));
    }

    [Fact]
    public void Le_texte_d_un_CV_Word_est_lu_paragraphe_par_paragraphe()
    {
        using MemoryStream flux = new();
        using (ZipArchive archive = new(flux, ZipArchiveMode.Create, leaveOpen: true))
        {
            using StreamWriter redacteur = new(archive.CreateEntry("word/document.xml").Open(), Encoding.UTF8);
            redacteur.Write(
                "<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body>" +
                "<w:p><w:r><w:t>Développeur </w:t></w:r><w:r><w:t>logiciel</w:t></w:r></w:p>" +
                "<w:p><w:r><w:t>Compétences : C#</w:t></w:r></w:p></w:body></w:document>");
        }

        flux.Position = 0;

        Assert.Equal(
            $"Développeur logiciel{Environment.NewLine}Compétences : C#",
            ExtracteurTexteDocument.Extraire(flux, "cv.docx"));
    }

    [Theory]
    [InlineData("cv.png", "image")]
    [InlineData("cv.txt", "   ")]
    [InlineData("cv.pdf", "ceci n'est pas un PDF")]
    public void Un_fichier_non_lisible_donne_un_message_clair(string nom, string contenu)
    {
        using MemoryStream flux = new(Encoding.UTF8.GetBytes(contenu));

        Assert.Throws<ExceptionValidationMetier>(() => ExtracteurTexteDocument.Extraire(flux, nom));
    }

    [Fact]
    public async Task La_sauvegarde_restitue_le_profil_les_CV_et_les_projets()
    {
        await service.EnregistrerAsync(new ProfilCandidat { Prenom = "Alex" }, Jeton);
        await service.EnregistrerCurriculumVitaeAsync(new CurriculumVitae { Nom = "Général", Contenu = "C#" }, Jeton);
        await service.EnregistrerProjetAsync(new Projet { Nom = "Jeu" }, Jeton);

        using MemoryStream flux = new();
        await new ServiceSauvegarde(baseDeDonnees).ExporterAsync(flux, Jeton);
        flux.Position = 0;

        using BaseDeDonneesTest destination = new();
        await new ServiceSauvegarde(destination).ImporterAsync(flux, Jeton);

        ServiceProfil relu = new(destination);
        Assert.Equal("Alex", (await relu.ObtenirAsync(Jeton)).Prenom);
        Assert.Equal("C#", Assert.Single(await relu.ListerCurriculumVitaeAsync(Jeton)).Contenu);
        Assert.Equal("Jeu", Assert.Single(await relu.ListerProjetsAsync(Jeton)).Nom);
    }

    [Fact]
    public async Task Importer_une_ancienne_sauvegarde_conserve_le_profil()
    {
        await service.EnregistrerProjetAsync(new Projet { Nom = "À garder" }, Jeton);
        using MemoryStream ancienne = new(Encoding.UTF8.GetBytes("{\"Version\":1,\"Entreprises\":[],\"Candidatures\":[]}"));

        await new ServiceSauvegarde(baseDeDonnees).ImporterAsync(ancienne, Jeton);

        Assert.Single(await service.ListerProjetsAsync(Jeton));
    }
}
