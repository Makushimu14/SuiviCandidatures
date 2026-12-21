using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace SuiviCandidatures.Coeur.Services;

/// <summary>Lit le texte d'un CV fourni en PDF, Word (.docx) ou texte brut.</summary>
public static class ExtracteurTexteDocument
{
    private static readonly XNamespace EspaceWord = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

    public static readonly IReadOnlyList<string> ExtensionsAcceptees = [".pdf", ".docx", ".txt"];

    /// <summary>Le flux doit permettre la recherche (MemoryStream ou fichier).</summary>
    public static string Extraire(Stream source, string nomFichier)
    {
        string extension = Path.GetExtension(nomFichier).ToLowerInvariant();
        if (!ExtensionsAcceptees.Contains(extension))
        {
            throw new ExceptionValidationMetier("Seuls les fichiers PDF, Word (.docx) et texte (.txt) sont acceptés.");
        }

        string texte;
        try
        {
            texte = extension switch
            {
                ".pdf" => LirePdf(source),
                ".docx" => LireWord(source),
                _ => new StreamReader(source, Encoding.UTF8).ReadToEnd()
            };
        }
        catch (Exception exception)
        {
            throw new ExceptionValidationMetier($"Ce fichier n'a pas pu être lu : {exception.Message}");
        }

        return string.IsNullOrWhiteSpace(texte)
            ? throw new ExceptionValidationMetier(
                "Aucun texte trouvé dans ce fichier (un CV scanné en image ne peut pas être lu). Collez le texte à la main.")
            : texte.Trim();
    }

    private static string LirePdf(Stream source)
    {
        using PdfDocument document = PdfDocument.Open(source);

        return string.Join(Environment.NewLine, document.GetPages().Select((Page page) => ContentOrderTextExtractor.GetText(page)));
    }

    private static string LireWord(Stream source)
    {
        using ZipArchive archive = new(source, ZipArchiveMode.Read, leaveOpen: true);
        ZipArchiveEntry entree = archive.GetEntry("word/document.xml")
            ?? throw new InvalidDataException("Ce n'est pas un document Word.");

        using Stream contenu = entree.Open();
        XDocument document = XDocument.Load(contenu);

        // Un paragraphe par ligne ; les zones de texte et tableaux, fréquents dans les CV, sont inclus.
        return string.Join(
            Environment.NewLine,
            document.Descendants(EspaceWord + "p")
                .Select(paragraphe => string.Concat(paragraphe.Elements()
                    .Where(e => e.Name != EspaceWord + "pPr")
                    .DescendantsAndSelf()
                    .Where(e => e.Name == EspaceWord + "t" || e.Name == EspaceWord + "tab")
                    .Where(e => e.Ancestors(EspaceWord + "p").First() == paragraphe)
                    .Select(e => e.Name == EspaceWord + "tab" ? "\t" : e.Value)))
                .Where(ligne => !string.IsNullOrWhiteSpace(ligne)));
    }
}
