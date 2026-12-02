// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Xml.Linq;

namespace Firmath.Presentation.Tests;

/// <summary>
/// El manifiesto del paquete de Windows declara qué archivos aparecen en «Abrir con». Los certificados (.p12 y .pfx)
/// tienen su propia asociación, sin verbos: salir en «Abrir con» no los hace predeterminados ni añade «Firmar con
/// FIRMATH», que sigue solo en la asociación del PDF.
/// </summary>
public sealed class ManifiestoDelPaqueteTests
{
    private static readonly XNamespace Uap = "http://schemas.microsoft.com/appx/manifest/uap/windows10";

    private static string RaizDelRepositorio()
    {
        var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta is not null && !File.Exists(Path.Combine(carpeta.FullName, "Firmath.slnx")))
        {
            carpeta = carpeta.Parent;
        }

        return carpeta?.FullName ?? throw new InvalidOperationException("No se encontró Firmath.slnx.");
    }

    private static XDocument Manifiesto() =>
        XDocument.Load(Path.Combine(RaizDelRepositorio(), "src", "Firmath.App.WinUI", "Package.appxmanifest"));

    // Cada uap:FileTypeAssociation de una extensión windows.fileTypeAssociation.
    private static List<XElement> Asociaciones() =>
        Manifiesto()
            .Descendants(Uap + "Extension")
            .Where(e => (string?)e.Attribute("Category") == "windows.fileTypeAssociation")
            .Descendants(Uap + "FileTypeAssociation")
            .ToList();

    private static IEnumerable<string> TiposDe(XElement asociacion) =>
        asociacion.Descendants(Uap + "FileType").Select(t => t.Value);

    private static List<XElement> VerbosDe(XElement asociacion) =>
        asociacion.Descendants().Where(e => e.Name.LocalName == "Verb").ToList();

    [Theory]
    [InlineData(".p12")]
    [InlineData(".pfx")]
    public void Cada_certificado_se_declara_como_tipo_de_archivo_soportado(string extension)
    {
        Assert.Contains(Asociaciones(), a => TiposDe(a).Contains(extension));
    }

    [Theory]
    [InlineData(".p12")]
    [InlineData(".pfx")]
    public void La_asociacion_de_un_certificado_no_tiene_verbos(string extension)
    {
        var asociacion = Asociaciones().Single(a => TiposDe(a).Contains(extension));

        Assert.Empty(VerbosDe(asociacion));
    }

    [Fact]
    public void El_PDF_sigue_con_el_verbo_firmar_y_es_el_unico_que_lo_tiene()
    {
        var conVerbo = Asociaciones().Where(a => VerbosDe(a).Any(v => (string?)v.Attribute("Id") == "firmar")).ToList();

        var asociacion = Assert.Single(conVerbo);
        Assert.Contains(".pdf", TiposDe(asociacion));
    }
}
