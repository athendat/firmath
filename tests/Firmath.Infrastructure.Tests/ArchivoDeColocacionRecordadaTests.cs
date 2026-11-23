// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using Firmath.Core.Firma;
using Firmath.Core.Pdf;
using Firmath.Infrastructure.Ajustes;

namespace Firmath.Infrastructure.Tests;

/// <summary>La colocación recordada en su JSON: ida y vuelta sobre una carpeta temporal.</summary>
public sealed class ArchivoDeColocacionRecordadaTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "firmath-colocacion", Guid.NewGuid().ToString("N"));

    private string Ruta => Path.Combine(_carpeta, "colocacion.json");

    public void Dispose()
    {
        if (Directory.Exists(_carpeta))
        {
            Directory.Delete(_carpeta, recursive: true);
        }
    }

    [Fact]
    public void Lo_que_se_guarda_se_lee_igual_desde_otra_instancia()
    {
        var guardada = new ColocacionRecordada(new Colocacion(3, new CajaPdf(210, 564, 390, 636)), 3, 612, 792, 90);

        new ArchivoDeColocacionRecordada(Ruta).Guardar(guardada);

        Assert.Equal(guardada, new ArchivoDeColocacionRecordada(Ruta).Leer());
    }

    [Fact]
    public void Un_json_anterior_sin_rotacion_se_lee_con_giro_cero()
    {
        Directory.CreateDirectory(_carpeta);
        File.WriteAllText(Ruta, """
            {
              "Pagina": 2,
              "Izquierda": 72,
              "Abajo": 100,
              "Derecha": 272,
              "Arriba": 170,
              "NumeroDePaginas": 2,
              "AnchoPagina": 612,
              "AltoPagina": 792
            }
            """);

        var leida = new ArchivoDeColocacionRecordada(Ruta).Leer();

        Assert.Equal(0, leida!.Rotacion);
        Assert.Equal(new Colocacion(2, new CajaPdf(72, 100, 272, 170)), leida.Colocacion);
    }

    [Fact]
    public void Sin_archivo_o_con_un_archivo_danado_no_hay_colocacion()
    {
        Assert.Null(new ArchivoDeColocacionRecordada(Ruta).Leer());

        Directory.CreateDirectory(_carpeta);
        File.WriteAllText(Ruta, "{ no es json");

        Assert.Null(new ArchivoDeColocacionRecordada(Ruta).Leer());
    }
}
