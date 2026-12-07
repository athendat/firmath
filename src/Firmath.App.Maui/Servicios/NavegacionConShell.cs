// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.App.Maui.Vistas;
using Firmath.Presentation.Ajustes;
using Firmath.Presentation.Bienvenida;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Colocar;
using Firmath.Presentation.Confirmar;
using Firmath.Presentation.CrearFirma;
using Firmath.Presentation.Firmado;
using Firmath.Presentation.Importar;
using Firmath.Presentation.Legal;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Verificar;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.App.Maui.Servicios;

/// <summary>
/// <see cref="INavigationService"/> sobre la pila de Shell (sin pestañas). Las reglas de la pila son
/// las de Presentation; aquí solo se reflejan en las páginas. Cada página recibe su ViewModel como
/// BindingContext.
/// </summary>
public sealed class NavegacionConShell : NavegacionBase
{
    // ViewModel → página. Cada pantalla nueva se añade aquí y se registra en DI.
    private static readonly Dictionary<Type, Type> Paginas = new()
    {
        [typeof(MesaViewModel)] = typeof(MesaPage),
        [typeof(ImportarCertificadoViewModel)] = typeof(ImportarCertificadoPage),
        [typeof(CertificadosViewModel)] = typeof(CertificadosPage),
        [typeof(ConfirmarViewModel)] = typeof(ConfirmarPage),
        [typeof(FirmadoViewModel)] = typeof(FirmadoPage),
        [typeof(AceptacionViewModel)] = typeof(AceptacionPage),
        [typeof(BienvenidaViewModel)] = typeof(BienvenidaPage),
        [typeof(CrearFirmaViewModel)] = typeof(CrearFirmaPage),
        [typeof(CropImageViewModel)] = typeof(CropImagePage),
        [typeof(ColocarViewModel)] = typeof(ColocarPage),
        [typeof(AjustesViewModel)] = typeof(AjustesPage),
        [typeof(VerificarViewModel)] = typeof(VerificarPage),
    };

    private readonly IServiceProvider _servicios;
    private readonly Movimiento _movimiento;

    // Si lo visible antes del cambio era una sección (Mesa, Verificar, Mis certificados o Ajustes).
    private bool _enUnaSeccion;

    public NavegacionConShell(IServiceProvider servicios, Movimiento movimiento)
        : base(servicios.GetRequiredService)
    {
        _servicios = servicios;
        _movimiento = movimiento;
    }

    private static INavigation Navegacion => Shell.Current.Navigation;

    protected override async Task MostrarAsync(CambioDeNavegacion cambio)
    {
        ArgumentNullException.ThrowIfNull(cambio);

        // Entre secciones no se anima: cada página de sección lleva su barra inferior y el fundido cruzado de Shell
        // fundía las dos barras (y el contenido) a la vez, así que la pantalla entera parpadeaba. Sin animación la barra
        // se queda quieta y solo cambia el contenido y la sección marcada. Al entrar en un flujo o salir de él sí se anima.
        var entreSecciones = _enUnaSeccion && NavegacionPrincipalVisible;
        _enUnaSeccion = NavegacionPrincipalVisible;
        var animar = !_movimiento.Reducido && !entreSecciones;
        var vm = cambio.ViewModelVisible;

        if (vm is MesaViewModel)
        {
            // La Mesa es la raíz del Shell: se vacía la pila y se le da su ViewModel.
            await Navegacion.PopToRootAsync(animar && !cambio.Nueva);
            _servicios.GetRequiredService<MesaPage>().BindingContext = vm;
            return;
        }

        if (cambio.Nueva)
        {
            var pagina = (Page)_servicios.GetRequiredService(Paginas[vm.GetType()]);
            pagina.BindingContext = vm;
            await Navegacion.PushAsync(pagina, animar);
            QuitarDebajoDeLaCima(cambio.Retiradas);
        }
        else
        {
            QuitarDebajoDeLaCima(cambio.Retiradas - 1);
            await Navegacion.PopAsync(animar);
        }
    }

    // Quita páginas justo debajo de la visible, sin tocar la raíz (la Mesa).
    private static void QuitarDebajoDeLaCima(int paginas)
    {
        for (var i = 0; i < paginas; i++)
        {
            var pila = Navegacion.NavigationStack;
            if (pila.Count <= 2)
            {
                return;
            }

            Navegacion.RemovePage(pila[^2]);
        }
    }
}
