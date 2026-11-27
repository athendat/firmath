// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.App.WinUI.Vistas;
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

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;

namespace Firmath.App.WinUI.Servicios;

/// <summary>
/// <see cref="INavigationService"/> sobre el <see cref="Frame"/> de la ventana principal. Las reglas
/// de la pila son las de Presentation; aquí solo se reflejan en el Frame. Cada página recibe su
/// ViewModel como parámetro de navegación, y al volver el Frame se lo devuelve. Tras cada cambio, la ventana
/// muestra u oculta la barra lateral y marca el destino actual; elegir un destino en ella lleva a él.
/// </summary>
public sealed class NavegacionConFrame : NavegacionBase
{
    // ViewModel → página. Cada pantalla nueva se añade aquí.
    private static readonly Dictionary<Type, Type> Paginas = new()
    {
        [typeof(MesaViewModel)] = typeof(MesaPage),
        [typeof(ImportarCertificadoViewModel)] = typeof(ImportarCertificadoPage),
        [typeof(ColocarViewModel)] = typeof(ColocarPage),
        [typeof(ConfirmarViewModel)] = typeof(ConfirmarPage),
        [typeof(FirmadoViewModel)] = typeof(FirmadoPage),
        [typeof(AceptacionViewModel)] = typeof(AceptacionPage),
        [typeof(BienvenidaViewModel)] = typeof(BienvenidaPage),
        [typeof(CrearFirmaViewModel)] = typeof(CrearFirmaPage),
        [typeof(AjustesViewModel)] = typeof(AjustesPage),
        [typeof(Firmath.Presentation.Verificar.VerificarViewModel)] = typeof(VerificarPage),
        [typeof(CertificadosViewModel)] = typeof(CertificadosPage),
    };

    private readonly MainWindow _ventana;
    private readonly Movimiento _movimiento;

    public NavegacionConFrame(IServiceProvider servicios, MainWindow ventana, Movimiento movimiento)
        : base(servicios.GetRequiredService)
    {
        _ventana = ventana;
        _movimiento = movimiento;
        _ventana.DestinoElegido += (_, destino) => _ = IrADestinoAsync(destino);
    }

    private Frame Marco => _ventana.Marco;

    protected override Task MostrarAsync(CambioDeNavegacion cambio)
    {
        ArgumentNullException.ThrowIfNull(cambio);
        var transicion = _movimiento.TransicionDePaso();

        if (cambio.Nueva)
        {
            // La página que estaba visible pasa a la BackStack al navegar: se quitan de la cima
            // tantas entradas como pantallas retiró la pila.
            Marco.Navigate(Paginas[cambio.ViewModelVisible.GetType()], cambio.ViewModelVisible, transicion);
            QuitarDeLaCima(cambio.Retiradas);
        }
        else
        {
            QuitarDeLaCima(cambio.Retiradas - 1);
            Marco.GoBack(transicion);
        }

        _ventana.MostrarBarra(NavegacionPrincipalVisible, DestinoActual);

        return Task.CompletedTask;
    }

    private void QuitarDeLaCima(int entradas)
    {
        var pila = Marco.BackStack;
        for (var i = 0; i < entradas && pila.Count > 0; i++)
        {
            pila.RemoveAt(pila.Count - 1);
        }
    }
}
