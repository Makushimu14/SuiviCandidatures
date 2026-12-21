using SuiviCandidatures.Coeur.Modeles;
using SuiviCandidatures.Presentation.ViewModels;

namespace SuiviCandidatures.Presentation.Vues;

public partial class PageProfil : ContentPage
{
    private readonly ProfilViewModel modeleVue;

    public PageProfil(ProfilViewModel modeleVue)
    {
        InitializeComponent();
        this.modeleVue = modeleVue;
        BindingContext = modeleVue;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await modeleVue.ChargerCommand.ExecuteAsync(null);
    }

    private void QuandModifierCurriculumVitaeClique(object? expediteur, EventArgs arguments)
    {
        if (expediteur is BindableObject { BindingContext: CurriculumVitae choisi })
        {
            modeleVue.ModifierCurriculumVitaeCommand.Execute(choisi);
        }
    }

    private void QuandSupprimerCurriculumVitaeClique(object? expediteur, EventArgs arguments)
    {
        if (expediteur is BindableObject { BindingContext: CurriculumVitae choisi })
        {
            modeleVue.SupprimerCurriculumVitaeCommand.Execute(choisi);
        }
    }

    private void QuandModifierProjetClique(object? expediteur, EventArgs arguments)
    {
        if (expediteur is BindableObject { BindingContext: Projet choisi })
        {
            modeleVue.ModifierProjetCommand.Execute(choisi);
        }
    }

    private void QuandSupprimerProjetClique(object? expediteur, EventArgs arguments)
    {
        if (expediteur is BindableObject { BindingContext: Projet choisi })
        {
            modeleVue.SupprimerProjetCommand.Execute(choisi);
        }
    }
}
