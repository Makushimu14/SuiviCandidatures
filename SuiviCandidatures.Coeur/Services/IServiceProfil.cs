using SuiviCandidatures.Coeur.Modeles;

namespace SuiviCandidatures.Coeur.Services;

/// <summary>Profil du candidat : informations personnelles, CV de base et projets.</summary>
public interface IServiceProfil
{
    /// <summary>Retourne le profil enregistré, ou un profil vide.</summary>
    Task<ProfilCandidat> ObtenirAsync(CancellationToken jeton = default);

    /// <summary>Lève ExceptionValidationMetier si le mail ou le téléphone est invalide.</summary>
    Task EnregistrerAsync(ProfilCandidat profil, CancellationToken jeton = default);

    Task<IReadOnlyList<CurriculumVitae>> ListerCurriculumVitaeAsync(CancellationToken jeton = default);

    /// <summary>Crée (Identifiant = 0) ou modifie un CV. Le nom et le contenu sont obligatoires.</summary>
    Task EnregistrerCurriculumVitaeAsync(CurriculumVitae curriculumVitae, CancellationToken jeton = default);

    Task SupprimerCurriculumVitaeAsync(int identifiant, CancellationToken jeton = default);

    Task<IReadOnlyList<Projet>> ListerProjetsAsync(CancellationToken jeton = default);

    /// <summary>Crée (Identifiant = 0) ou modifie un projet. Le nom est obligatoire.</summary>
    Task EnregistrerProjetAsync(Projet projet, CancellationToken jeton = default);

    Task SupprimerProjetAsync(int identifiant, CancellationToken jeton = default);
}
