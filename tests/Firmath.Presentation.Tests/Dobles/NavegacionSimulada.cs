// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Certificados;
using Firmath.Infrastructure;
using Firmath.Infrastructure.Certificados;
using Firmath.Pdf.IText;
using Firmath.Presentation.Certificados;
using Firmath.Presentation.Mesa;
using Firmath.Presentation.Navegacion;
using Firmath.Presentation.Recientes;

namespace Firmath.Presentation.Tests.Dobles;

/// <summary>
/// <see cref="INavigationService"/> simulado para las pruebas S3: usa las reglas de la pila
/// de Presentation y, en lugar de mostrar páginas, recuerda qué ViewModel quedó a la vista.
/// </summary>
internal sealed class NavegacionSimulada : NavegacionBase
{
    /// <summary>Con ViewModels de prueba sueltos (sin DI).</summary>
    public NavegacionSimulada()
        : this(new FabricaSencilla())
    {
    }

    /// <summary>Con los ViewModels que entrega <paramref name="crearViewModel"/> (normalmente, el DI real).</summary>
    public NavegacionSimulada(Func<Type, object> crearViewModel)
        : base(crearViewModel)
    {
    }

    private NavegacionSimulada(FabricaSencilla fabrica)
        : base(fabrica.Crear)
    {
        fabrica.Navegacion = this;
    }

    /// <summary>El ViewModel que la app estaría mostrando.</summary>
    public object? Visible { get; private set; }

    /// <summary>Cuántas pantallas retiró la plataforma en total.</summary>
    public int PantallasRetiradas { get; private set; }

    protected override Task MostrarAsync(CambioDeNavegacion cambio)
    {
        PantallasRetiradas += cambio.Retiradas;
        Visible = cambio.ViewModelVisible;
        return Task.CompletedTask;
    }

    private sealed class FabricaSencilla
    {
        public NavegacionSimulada? Navegacion { get; set; }

        public object Crear(Type tipo) =>
            tipo == typeof(MesaViewModel)
                ? CrearMesa()
                : Activator.CreateInstance(tipo)!;

        private MesaViewModel CrearMesa()
        {
            var gestion = new GestionarCertificados(new AlmacenDeCertificadosEnMemoria(), new RelojDelSistema());
            return new MesaViewModel(
                    new FilePickerSimulado(),
                    new Firmath.Core.Pdf.AbrirPdf(new ITextPdfEngine()),
                    new CertificadoEnSesion(),
                    Navegacion!,
                    new AlmacenDeRecientesEnMemoria(),
                    new RelojDelSistema(),
                    gestion,
                    new Colocar.ContinuarConElPdf(Navegacion!, new Servicios.SinPaginas()),
                    new Firmath.Presentation.Certificados.TarjetaDelCertificado(gestion, () => Navegacion!, new RelojDelSistema()));
        }
    }
}
