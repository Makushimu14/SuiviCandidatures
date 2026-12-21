namespace SuiviCandidatures.Coeur.Modeles;

/// <summary>Informations du candidat qui serviront à rédiger les messages de candidature. Une seule ligne en base.</summary>
public class ProfilCandidat
{
    public const int IdentifiantUnique = 1;

    public int Identifiant { get; set; } = IdentifiantUnique;

    public string? Prenom { get; set; }

    public string? Nom { get; set; }

    public string? Mail { get; set; }

    public string? Telephone { get; set; }

    public string? Ville { get; set; }

    public string? TitreProfessionnel { get; set; }

    public string? Presentation { get; set; }

    public string? Atouts { get; set; }

    /// <summary>Ce que le candidat recherche et ce qui le motive.</summary>
    public string? Motivations { get; set; }

    public string? Disponibilite { get; set; }

    /// <summary>Ton souhaité pour les messages, et ce qu'il ne faut pas y écrire.</summary>
    public string? ConsignesRedaction { get; set; }
}
