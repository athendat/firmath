// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Reflection;
using System.Runtime.Loader;

using Firmath.Core.Pdf;
using Firmath.Infrastructure.Certificados;
using Firmath.Infrastructure.Cms;
using Firmath.Pdf.IText;
using Firmath.Pruebas.Comun;

namespace Firmath.Pdf.Contract.Tests;

/// <summary>
/// iText registra los valores por defecto de layout y forms con <c>Assembly.Load("iText.Layout")</c> y
/// <c>Assembly.Load("iText.Forms")</c>, y se traga el error si falla. En Windows funciona porque el nombre no distingue
/// mayúsculas (los ensamblados son <c>itext.layout</c> e <c>itext.forms</c>); en Android esa carga falla
/// (FileNotFoundException) y la firma visible caía con NullReferenceException, que se mostraba como «PDF dañado».
/// Aquí se imita con un contexto de carga propio donde iText solo se encuentra por el nombre exacto de su archivo.
/// </summary>
public sealed class ITextComoEnAndroidTests : IDisposable
{
    private readonly Entorno e = new();

    public void Dispose() => e.Dispose();

    [Fact]
    public void La_firma_visible_funciona_aunque_iText_no_pueda_cargar_sus_registros_por_nombre()
    {
        var contexto = new CargaComoEnAndroid();
        try
        {
            var tipo = contexto.LoadFromAssemblyPath(typeof(ITextPdfEngine).Assembly.Location).GetType(typeof(ITextPdfEngine).FullName!)!;
            var motor = (IPdfEngine)Activator.CreateInstance(tipo)!;
            using var c = new LectorPkcs12().Leer(CertificadosDePrueba.Pkcs12(), CertificadosDePrueba.Contrasena).Certificado!;
            var original = e.Pdf();
            var destino = e.Ruta("visible.pdf");
            motor.Abrir(original); // Como FirmarDocumento: iText arranca su contenedor antes de cargar layout y forms.

            motor.Firmar(new PeticionDeFirmaPdf(original, destino, AlgoritmoHash.Sha256, d => new FirmanteCmsCades().Firmar(d, c, AlgoritmoHash.Sha256))
            {
                CertificadoFirmante = c.Certificado.RawData,
                Colocacion = new Colocacion(1, CajaPdf.DesdeTamano(72, 100, 200, 70)),
                // Del tamaño de las que dibuja la app: no cabe a la primera e iText repite la maquetación (usa el contenedor).
                AparienciaPng = Entorno.Png(600, 210, new byte[600 * 210 * 4]),
            });

            Assert.True(Assert.Single(VerificadorIndependiente.Verificar(File.ReadAllBytes(destino))).Integra);
        }
        finally
        {
            contexto.Unload();
        }
    }

    /// <summary>
    /// Carga aquí el motor, iText y BouncyCastle solo si el nombre pedido coincide exactamente con el del archivo; si no,
    /// falla como en Android. Lo demás (Core, el runtime) se comparte con el contexto por defecto.
    /// </summary>
    private sealed class CargaComoEnAndroid() : AssemblyLoadContext(nameof(CargaComoEnAndroid), isCollectible: true)
    {
        private static readonly string Carpeta = Path.GetDirectoryName(typeof(ITextPdfEngine).Assembly.Location)!;

        protected override Assembly? Load(AssemblyName assemblyName)
        {
            var simple = assemblyName.Name!;
            bool propio = simple.StartsWith("itext", StringComparison.OrdinalIgnoreCase) || simple.StartsWith("BouncyCastle", StringComparison.OrdinalIgnoreCase);
            if (!propio) return null;
            var archivo = Directory.GetFiles(Carpeta, "*.dll").FirstOrDefault(f => Path.GetFileNameWithoutExtension(f) == simple);
            return archivo is null
                ? throw new FileNotFoundException($"No hay «{simple}.dll» con ese nombre exacto (como en Android).")
                : LoadFromAssemblyPath(archivo);
        }
    }
}
