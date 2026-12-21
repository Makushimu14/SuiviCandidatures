namespace SuiviCandidatures.Coeur.Modeles;

/// <summary>CV de base, conservé sous forme de texte : il servira à préparer un CV adapté à chaque offre.</summary>
public class CurriculumVitae
{
    public int Identifiant { get; set; }

    public string Nom { get; set; } = string.Empty;

    public string Contenu { get; set; } = string.Empty;
}
