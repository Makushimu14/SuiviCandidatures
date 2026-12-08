namespace SuiviCandidatures.Coeur.Services;

public interface IServiceExportCsv
{
    /// <summary>
    /// Écrit les candidatures en CSV lisible par Excel, une ligne par candidature, de la plus récente à la plus ancienne.
    /// Ce fichier sert à la consultation : il ne peut pas être réimporté (la sauvegarde JSON sert à cela).
    /// </summary>
    Task ExporterAsync(Stream destination, CancellationToken jeton = default);
}
