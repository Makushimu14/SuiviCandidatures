using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SuiviCandidatures.Coeur.Donnees;
using SuiviCandidatures.Coeur.Extensions;
using SuiviCandidatures.Coeur.Modeles;

namespace SuiviCandidatures.Coeur.Services;

public sealed class ServiceExportCsv(IDbContextFactory<ContexteBaseDeDonnees> fabrique) : IServiceExportCsv
{
    // Point-virgule : séparateur attendu par Excel avec les paramètres régionaux français.
    private const char Separateur = ';';
    private const string FinDeLigne = "\r\n";
    private const string SeparateurValeurs = " | ";

    /// <summary>Au-delà de ce nombre de chiffres, Excel passe en notation scientifique.</summary>
    private const int NombreMaximumChiffres = 11;

    private static readonly string[] EnTetes =
    [
        "Date de candidature",
        "Entreprise",
        "Titre de l'offre",
        "Statut",
        "Type de candidature",
        "Type de contrat",
        "Adresse",
        "Code postal",
        "Ville",
        "Sites",
        "Références",
        "Liens",
        "Contacts",
        "Commentaires"
    ];

    public async Task ExporterAsync(Stream destination, CancellationToken jeton = default)
    {
        await using ContexteBaseDeDonnees contexte = await fabrique.CreateDbContextAsync(jeton);

        List<Candidature> candidatures = await contexte.Candidatures
            .AsNoTracking()
            .Include(c => c.Entreprise)
            .Include(c => c.Adresse)
            .Include(c => c.Offres)
            .Include(c => c.Contacts)
            .AsSplitQuery()
            .OrderByDescending(c => c.DateCandidature)
            .ThenByDescending(c => c.Identifiant)
            .ToListAsync(jeton);

        StringBuilder texte = new();
        AjouterLigne(texte, EnTetes);
        foreach (Candidature candidature in candidatures)
        {
            AjouterLigne(texte, Colonnes(candidature));
        }

        // La marque d'ordre des octets permet à Excel de reconnaître l'UTF-8 et d'afficher les accents.
        await using StreamWriter redacteur = new(destination, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), leaveOpen: true);
        await redacteur.WriteAsync(texte, jeton);
    }

    private static string?[] Colonnes(Candidature candidature)
    {
        List<OffreCandidature> offres = candidature.Offres.OrderBy(o => o.Identifiant).ToList();

        return
        [
            candidature.DateCandidature.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
            candidature.Entreprise.Nom,
            candidature.TitreOffre,
            candidature.Statut.ObtenirLibelle(),
            candidature.TypeCandidature.ObtenirLibelle(),
            candidature.TypeContrat.ObtenirLibelle(),
            candidature.Adresse?.Adresse,
            candidature.Adresse?.CodePostal,
            candidature.Adresse?.Ville,
            Reunir(offres.Select(o => o.NomSite)),
            Reunir(offres.Select(o => o.Reference)),
            Reunir(offres.Select(o => o.Lien)),
            Reunir(candidature.Contacts.OrderBy(c => c.Identifiant).Select(Presenter)),
            candidature.Commentaires
        ];
    }

    private static string Presenter(Contact contact)
    {
        string nom = $"{contact.Prenom} {contact.Nom}".Trim();
        string?[] details = [nom, contact.Role, contact.Mail, contact.Telephone];

        return string.Join(", ", details.Where(detail => !string.IsNullOrWhiteSpace(detail)));
    }

    private static string Reunir(IEnumerable<string?> valeurs) =>
        string.Join(SeparateurValeurs, valeurs.Where(valeur => !string.IsNullOrWhiteSpace(valeur)));

    private static void AjouterLigne(StringBuilder texte, IEnumerable<string?> valeurs) =>
        texte.AppendJoin(Separateur, valeurs.Select(Echapper)).Append(FinDeLigne);

    private static string Echapper(string? valeur)
    {
        if (string.IsNullOrEmpty(valeur))
        {
            return string.Empty;
        }

        if (EstUnNombreQuExcelAltererait(valeur))
        {
            // La forme ="…" oblige Excel à garder le texte tel quel (zéro initial, tous les chiffres).
            valeur = $"=\"{valeur}\"";
        }
        else if (valeur[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
        {
            // Excel exécuterait ce texte comme une formule : l'apostrophe l'en empêche.
            valeur = "'" + valeur;
        }

        return valeur.AsSpan().IndexOfAny([Separateur, '"', '\r', '\n']) < 0
            ? valeur
            : $"\"{valeur.Replace("\"", "\"\"")}\"";
    }

    private static bool EstUnNombreQuExcelAltererait(string valeur) =>
        valeur.Length > 1
        && valeur.All(char.IsAsciiDigit)
        && (valeur[0] == '0' || valeur.Length > NombreMaximumChiffres);
}
