using Firmath.Presentation.Mesa;

using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace Firmath.App.WinUI.Vistas;

/// <summary>La Mesa. Recibe su ViewModel como parámetro de navegación.</summary>
public sealed partial class MesaPage : Page
{
    public MesaPage()
    {
        InitializeComponent();
    }

    /// <summary>El ViewModel de la Mesa.</summary>
    public MesaViewModel ViewModel { get; private set; } = null!;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = (MesaViewModel)e.Parameter;
        base.OnNavigatedTo(e);
    }
}
