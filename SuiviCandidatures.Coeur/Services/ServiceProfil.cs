using Microsoft.EntityFrameworkCore;
using SuiviCandidatures.Coeur.Donnees;
using SuiviCandidatures.Coeur.Modeles;

namespace SuiviCandidatures.Coeur.Services;

public sealed class ServiceProfil(IDbContextFactory<ContexteBaseDeDonnees> fabrique) : IServiceProfil
{
    public async Task<ProfilCandidat> ObtenirAsync(CancellationToken jeton = default)
    {
        await using ContexteBaseDeDonnees contexte = await fabrique.CreateDbContextAsync(jeton);

        return await contexte.Profils.AsNoTracking().FirstOrDefaultAsync(jeton) ?? new ProfilCandidat();
    }

    public async Task EnregistrerAsync(ProfilCandidat profil, CancellationToken jeton = default)
    {
        ValidationAdresse.ValiderMail(profil.Mail);
        ValidationAdresse.ValiderTelephone(profil.Telephone);

        profil.Identifiant = ProfilCandidat.IdentifiantUnique;
        profil.Prenom = Nettoyer(profil.Prenom);
        profil.Nom = Nettoyer(profil.Nom);
        profil.Mail = Nettoyer(profil.Mail);
        profil.Telephone = Nettoyer(profil.Telephone);
        profil.Ville = Nettoyer(profil.Ville);
        profil.TitreProfessionnel = Nettoyer(profil.TitreProfessionnel);
        profil.Presentation = Nettoyer(profil.Presentation);
        profil.Atouts = Nettoyer(profil.Atouts);
        profil.Motivations = Nettoyer(profil.Motivations);
        profil.Disponibilite = Nettoyer(profil.Disponibilite);
        profil.ConsignesRedaction = Nettoyer(profil.ConsignesRedaction);

        await using ContexteBaseDeDonnees contexte = await fabrique.CreateDbContextAsync(jeton);

        if (await contexte.Profils.AnyAsync(jeton))
        {
            contexte.Profils.Update(profil);
        }
        else
        {
            contexte.Profils.Add(profil);
        }

        await contexte.SaveChangesAsync(jeton);
    }

    public async Task<IReadOnlyList<CurriculumVitae>> ListerCurriculumVitaeAsync(CancellationToken jeton = default)
    {
        await using ContexteBaseDeDonnees contexte = await fabrique.CreateDbContextAsync(jeton);

        return await contexte.CurriculumVitae.AsNoTracking().OrderBy(c => c.Nom).ThenBy(c => c.Identifiant).ToListAsync(jeton);
    }

    public async Task EnregistrerCurriculumVitaeAsync(CurriculumVitae curriculumVitae, CancellationToken jeton = default)
    {
        curriculumVitae.Nom = Nettoyer(curriculumVitae.Nom)
            ?? throw new ExceptionValidationMetier("Le nom du CV est obligatoire.");
        curriculumVitae.Contenu = Nettoyer(curriculumVitae.Contenu)
            ?? throw new ExceptionValidationMetier("Le contenu du CV est obligatoire.");

        await using ContexteBaseDeDonnees contexte = await fabrique.CreateDbContextAsync(jeton);

        if (curriculumVitae.Identifiant == 0)
        {
            contexte.CurriculumVitae.Add(curriculumVitae);
        }
        else if (await contexte.CurriculumVitae.AnyAsync(c => c.Identifiant == curriculumVitae.Identifiant, jeton))
        {
            contexte.CurriculumVitae.Update(curriculumVitae);
        }
        else
        {
            throw new ExceptionValidationMetier("Ce CV n'existe plus.");
        }

        await contexte.SaveChangesAsync(jeton);
    }

    public async Task SupprimerCurriculumVitaeAsync(int identifiant, CancellationToken jeton = default)
    {
        await using ContexteBaseDeDonnees contexte = await fabrique.CreateDbContextAsync(jeton);

        await contexte.CurriculumVitae.Where(c => c.Identifiant == identifiant).ExecuteDeleteAsync(jeton);
    }

    public async Task<IReadOnlyList<Projet>> ListerProjetsAsync(CancellationToken jeton = default)
    {
        await using ContexteBaseDeDonnees contexte = await fabrique.CreateDbContextAsync(jeton);

        return await contexte.Projets.AsNoTracking().OrderBy(p => p.Nom).ThenBy(p => p.Identifiant).ToListAsync(jeton);
    }

    public async Task EnregistrerProjetAsync(Projet projet, CancellationToken jeton = default)
    {
        string nom = Nettoyer(projet.Nom) ?? throw new ExceptionValidationMetier("Le nom du projet est obligatoire.");
        string? lien = LiensWeb.Normaliser(projet.Lien);
        if (lien is not null && !LiensWeb.EstValide(lien))
        {
            throw new ExceptionValidationMetier("Le lien du projet n'est pas une adresse web valide.");
        }

        projet.Nom = nom;
        projet.Lien = lien;
        projet.Description = Nettoyer(projet.Description);
        projet.Technologies = Nettoyer(projet.Technologies);
        projet.Role = Nettoyer(projet.Role);

        await using ContexteBaseDeDonnees contexte = await fabrique.CreateDbContextAsync(jeton);

        if (projet.Identifiant == 0)
        {
            contexte.Projets.Add(projet);
        }
        else if (await contexte.Projets.AnyAsync(p => p.Identifiant == projet.Identifiant, jeton))
        {
            contexte.Projets.Update(projet);
        }
        else
        {
            throw new ExceptionValidationMetier("Ce projet n'existe plus.");
        }

        await contexte.SaveChangesAsync(jeton);
    }

    public async Task SupprimerProjetAsync(int identifiant, CancellationToken jeton = default)
    {
        await using ContexteBaseDeDonnees contexte = await fabrique.CreateDbContextAsync(jeton);

        await contexte.Projets.Where(p => p.Identifiant == identifiant).ExecuteDeleteAsync(jeton);
    }

    private static string? Nettoyer(string? valeur) => string.IsNullOrWhiteSpace(valeur) ? null : valeur.Trim();
}
