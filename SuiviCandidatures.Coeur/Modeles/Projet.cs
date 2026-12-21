namespace SuiviCandidatures.Coeur.Modeles;

/// <summary>Projet du candidat, que la rédaction d'une candidature pourra mettre en avant.</summary>
public class Projet
{
    public int Identifiant { get; set; }

    public string Nom { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? Technologies { get; set; }

    public string? Role { get; set; }

    public string? Lien { get; set; }
}
