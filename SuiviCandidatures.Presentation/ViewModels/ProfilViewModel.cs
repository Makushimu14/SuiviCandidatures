using System.Collections.ObjectModel;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SuiviCandidatures.Coeur.Modeles;
using SuiviCandidatures.Coeur.Services;
using SuiviCandidatures.Presentation.Services;

namespace SuiviCandidatures.Presentation.ViewModels;

/// <summary>Page « Profil » : informations du candidat, CV de base et projets.</summary>
public partial class ProfilViewModel(IServiceProfil serviceProfil, IServiceDialogues dialogues) : ViewModelDeBase
{
    // État du formulaire au dernier chargement : sert à ne pas écraser une saisie en cours en changeant de page.
    private string profilCharge = string.Empty;

    public override string Titre => "Profil";

    public ObservableCollection<CurriculumVitae> CurriculumVitae { get; } = [];

    public ObservableCollection<Projet> Projets { get; } = [];

    public bool AucunCurriculumVitae => CurriculumVitae.Count == 0;

    public bool AucunProjet => Projets.Count == 0;

    [ObservableProperty]
    private ProfilCandidat profil = new();

    [ObservableProperty]
    private string messageProfil = string.Empty;

    [ObservableProperty]
    private CurriculumVitae curriculumVitaeEnEdition = new();

    [ObservableProperty]
    private bool formulaireCurriculumVitaeVisible;

    [ObservableProperty]
    private string messageCurriculumVitae = string.Empty;

    [ObservableProperty]
    private Projet projetEnEdition = new();

    [ObservableProperty]
    private bool formulaireProjetVisible;

    [ObservableProperty]
    private string messageProjet = string.Empty;

    [RelayCommand]
    private async Task ChargerAsync()
    {
        try
        {
            if (profilCharge.Length == 0 || JsonSerializer.Serialize(Profil) == profilCharge)
            {
                Profil = await serviceProfil.ObtenirAsync();
                profilCharge = JsonSerializer.Serialize(Profil);
                MessageProfil = string.Empty;
            }

            await ChargerCurriculumVitaeAsync();
            await ChargerProjetsAsync();
        }
        catch (Exception exception)
        {
            MessageProfil = $"Chargement impossible : {exception.Message}";
        }
    }

    [RelayCommand]
    private async Task EnregistrerProfilAsync()
    {
        MessageProfil = await ExecuterAsync(async () =>
        {
            await serviceProfil.EnregistrerAsync(Profil);
            Profil = await serviceProfil.ObtenirAsync();
            profilCharge = JsonSerializer.Serialize(Profil);
        }) ?? "Informations enregistrées.";
    }

    // ----- CV -----

    [RelayCommand]
    private void AjouterCurriculumVitae() => OuvrirCurriculumVitae(new CurriculumVitae());

    [RelayCommand]
    private void ModifierCurriculumVitae(CurriculumVitae choisi) =>
        OuvrirCurriculumVitae(new CurriculumVitae { Identifiant = choisi.Identifiant, Nom = choisi.Nom, Contenu = choisi.Contenu });

    [RelayCommand]
    private void AnnulerCurriculumVitae() => FormulaireCurriculumVitaeVisible = false;

    [RelayCommand]
    private async Task ImporterFichierAsync()
    {
        MessageCurriculumVitae = await ExecuterAsync(async () =>
        {
            FileResult? fichier = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Choisir un CV (PDF, Word ou texte)",
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.WinUI, ExtracteurTexteDocument.ExtensionsAcceptees },
                    {
                        DevicePlatform.MacCatalyst,
                        ["com.adobe.pdf", "org.openxmlformats.wordprocessingml.document", "public.plain-text"]
                    }
                })
            });
            if (fichier is null)
            {
                return;
            }

            using MemoryStream contenu = new();
            await using (Stream flux = await fichier.OpenReadAsync())
            {
                await flux.CopyToAsync(contenu);
            }

            contenu.Position = 0;
            string texte = ExtracteurTexteDocument.Extraire(contenu, fichier.FileName);
            string nom = CurriculumVitaeEnEdition.Nom;
            OuvrirCurriculumVitae(new CurriculumVitae
            {
                Identifiant = CurriculumVitaeEnEdition.Identifiant,
                Nom = string.IsNullOrWhiteSpace(nom) ? Path.GetFileNameWithoutExtension(fichier.FileName) : nom,
                Contenu = texte
            });
        }) ?? string.Empty;
    }

    [RelayCommand]
    private async Task EnregistrerCurriculumVitaeAsync()
    {
        MessageCurriculumVitae = await ExecuterAsync(async () =>
        {
            await serviceProfil.EnregistrerCurriculumVitaeAsync(CurriculumVitaeEnEdition);
            FormulaireCurriculumVitaeVisible = false;
            await ChargerCurriculumVitaeAsync();
        }) ?? string.Empty;
    }

    [RelayCommand]
    private async Task SupprimerCurriculumVitaeAsync(CurriculumVitae choisi)
    {
        if (!await dialogues.ConfirmerAsync("Supprimer le CV", $"Supprimer « {choisi.Nom} » ?", "Supprimer", "Annuler"))
        {
            return;
        }

        MessageCurriculumVitae = await ExecuterAsync(async () =>
        {
            await serviceProfil.SupprimerCurriculumVitaeAsync(choisi.Identifiant);
            FormulaireCurriculumVitaeVisible = false;
            await ChargerCurriculumVitaeAsync();
        }) ?? string.Empty;
    }

    // ----- Projets -----

    [RelayCommand]
    private void AjouterProjet() => OuvrirProjet(new Projet());

    [RelayCommand]
    private void ModifierProjet(Projet choisi) => OuvrirProjet(new Projet
    {
        Identifiant = choisi.Identifiant,
        Nom = choisi.Nom,
        Description = choisi.Description,
        Technologies = choisi.Technologies,
        Role = choisi.Role,
        Lien = choisi.Lien
    });

    [RelayCommand]
    private void AnnulerProjet() => FormulaireProjetVisible = false;

    [RelayCommand]
    private async Task EnregistrerProjetAsync()
    {
        MessageProjet = await ExecuterAsync(async () =>
        {
            await serviceProfil.EnregistrerProjetAsync(ProjetEnEdition);
            FormulaireProjetVisible = false;
            await ChargerProjetsAsync();
        }) ?? string.Empty;
    }

    [RelayCommand]
    private async Task SupprimerProjetAsync(Projet choisi)
    {
        if (!await dialogues.ConfirmerAsync("Supprimer le projet", $"Supprimer « {choisi.Nom} » ?", "Supprimer", "Annuler"))
        {
            return;
        }

        MessageProjet = await ExecuterAsync(async () =>
        {
            await serviceProfil.SupprimerProjetAsync(choisi.Identifiant);
            FormulaireProjetVisible = false;
            await ChargerProjetsAsync();
        }) ?? string.Empty;
    }

    private void OuvrirCurriculumVitae(CurriculumVitae curriculumVitae)
    {
        CurriculumVitaeEnEdition = curriculumVitae;
        MessageCurriculumVitae = string.Empty;
        FormulaireCurriculumVitaeVisible = true;
    }

    private void OuvrirProjet(Projet projet)
    {
        ProjetEnEdition = projet;
        MessageProjet = string.Empty;
        FormulaireProjetVisible = true;
    }

    private async Task ChargerCurriculumVitaeAsync()
    {
        IReadOnlyList<CurriculumVitae> liste = await serviceProfil.ListerCurriculumVitaeAsync();
        CurriculumVitae.Clear();
        foreach (CurriculumVitae element in liste)
        {
            CurriculumVitae.Add(element);
        }

        OnPropertyChanged(nameof(AucunCurriculumVitae));
    }

    private async Task ChargerProjetsAsync()
    {
        IReadOnlyList<Projet> liste = await serviceProfil.ListerProjetsAsync();
        Projets.Clear();
        foreach (Projet element in liste)
        {
            Projets.Add(element);
        }

        OnPropertyChanged(nameof(AucunProjet));
    }

    /// <summary>Exécute une action et retourne le message d'erreur à afficher, ou null si tout s'est bien passé.</summary>
    private static async Task<string?> ExecuterAsync(Func<Task> action)
    {
        try
        {
            await action();
            return null;
        }
        catch (ExceptionValidationMetier exception)
        {
            return exception.Message;
        }
        catch (Exception exception)
        {
            return $"Opération impossible : {exception.Message}";
        }
    }
}
