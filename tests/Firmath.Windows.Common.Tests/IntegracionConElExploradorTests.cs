// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Presentation.Servicios;

namespace Firmath.Windows.Common.Tests;

/// <summary>
/// Cómo llegan los PDF de «Firmar con FIRMATH»: el menú moderno lanza la app con <c>--firmar "ruta"</c>, el verbo
/// clásico igual, y «Abrir con» la activa con el archivo. Con la app cerrada, el PDF espera a que la app esté lista.
/// </summary>
public sealed class IntegracionConElExploradorTests
{
    private readonly HiloDeInterfazSimulado _hiloUi = new();
    private readonly List<string> _abiertos = [];

    private Func<string, Task> Abrir => ruta =>
    {
        Assert.True(_hiloUi.Dentro, "Los PDF se entregan en el hilo de la interfaz.");
        _abiertos.Add(ruta);
        return Task.CompletedTask;
    };

    [Fact]
    public void El_PDF_con_el_que_se_lanzo_la_app_se_entrega_cuando_la_app_esta_lista()
    {
        var shell = new IntegracionConElExplorador(_hiloUi);
        shell.RecibirArgumentos(@"--firmar ""C:\Users\María\Documentos\Mi contrato.pdf""");
        Assert.Empty(_abiertos);

        shell.AlRecibirArchivo(Abrir);

        Assert.Equal([@"C:\Users\María\Documentos\Mi contrato.pdf"], _abiertos);
    }

    [Fact]
    public void Con_la_app_ya_abierta_el_PDF_redirigido_se_entrega_enseguida()
    {
        var shell = new IntegracionConElExplorador(_hiloUi);
        shell.AlRecibirArchivo(Abrir);

        shell.RecibirArgumentos(@"--firmar ""D:\factura.pdf""");
        shell.RecibirArchivo(@"D:\otro.pdf");

        Assert.Equal([@"D:\factura.pdf", @"D:\otro.pdf"], _abiertos);
    }

    [Fact]
    public void Un_certificado_que_llega_antes_de_que_la_app_este_lista_se_entrega_como_cualquier_archivo()
    {
        var shell = new IntegracionConElExplorador(_hiloUi);
        shell.RecibirArchivo(@"C:\Users\María\Descargas\Certificado XETID.pfx");
        Assert.Empty(_abiertos);

        shell.AlRecibirArchivo(Abrir);

        Assert.Equal([@"C:\Users\María\Descargas\Certificado XETID.pfx"], _abiertos);
    }

    [Fact]
    public void Con_la_app_abierta_un_certificado_se_entrega_enseguida()
    {
        var shell = new IntegracionConElExplorador(_hiloUi);
        shell.AlRecibirArchivo(Abrir);

        shell.RecibirArchivo(@"D:\Certificados\mi-certificado.p12");

        Assert.Equal([@"D:\Certificados\mi-certificado.p12"], _abiertos);
    }

    [Theory]
    [InlineData("")]
    [InlineData("--otra-cosa")]
    [InlineData("--firmar")]
    [InlineData(@"""C:\Program Files\FIRMATH\Firmath.App.WinUI.exe""")]
    public void Lanzar_la_app_sin_un_PDF_no_abre_nada(string argumentos)
    {
        var shell = new IntegracionConElExplorador(_hiloUi);
        shell.RecibirArgumentos(argumentos);

        shell.AlRecibirArchivo(Abrir);

        Assert.Empty(_abiertos);
    }

    [Theory]
    [InlineData(@"--firmar C:\sin\espacios.pdf", @"C:\sin\espacios.pdf")]
    [InlineData(@"""C:\Apps\Firmath.App.WinUI.exe"" --firmar ""C:\con espacios\a.pdf""", @"C:\con espacios\a.pdf")]
    public void Entiende_la_ruta_con_o_sin_comillas_y_con_el_ejecutable_delante(string argumentos, string esperada)
    {
        var shell = new IntegracionConElExplorador(_hiloUi);
        shell.AlRecibirArchivo(Abrir);

        shell.RecibirArgumentos(argumentos);

        Assert.Equal([esperada], _abiertos);
    }

    private sealed class HiloDeInterfazSimulado : IDispatcher
    {
        public bool Dentro { get; private set; }

        public bool EnHiloUi => Dentro;

        public Task InvokeAsync(Action accion)
        {
            Dentro = true;
            try
            {
                accion();
            }
            finally
            {
                Dentro = false;
            }

            return Task.CompletedTask;
        }
    }
}
