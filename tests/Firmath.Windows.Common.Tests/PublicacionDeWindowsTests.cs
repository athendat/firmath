// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Firmath.Windows.Common.Tests;

/// <summary>
/// Guardas sobre la publicación de la app WinUI para Windows: el MSIX tiene que llevar el runtime de .NET para
/// arrancar en un PC limpio, y el instalador no puede publicarse sin él (#29).
/// </summary>
public sealed class PublicacionDeWindowsTests
{
    private static string Raiz()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Firmath.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return dir.FullName;
    }

    private static string Leer(params string[] ruta) => File.ReadAllText(Path.Combine(new[] { Raiz() }.Concat(ruta).ToArray()));

    [Fact]
    public void La_app_WinUI_se_publica_autocontenida_en_todas_las_configuraciones_salvo_Debug()
    {
        // Sin SelfContained el MSIX depende del framework y el equipo limpio pide instalar .NET. Va en el csproj de la app,
        // con la misma condición que PublishReadyToRun, y no como -p: global, que llegaría a las librerías net11.0 (#29).
        var csproj = XDocument.Parse(Leer("src", "Firmath.App.WinUI", "Firmath.App.WinUI.csproj"));
        var autocontenida = csproj.Descendants("SelfContained").ToList();

        Assert.Single(autocontenida);
        var elemento = autocontenida[0];
        Assert.Equal("true", elemento.Value.Trim());
        Assert.Equal("'$(Configuration)' != 'Debug'", (string?)elemento.Attribute("Condition"));
    }

    [Fact]
    public void El_csproj_de_la_app_nunca_activa_PublishTrimmed()
    {
        // El instalador no recorta en 1.0.0 (WinUI, la reflexión de BouncyCastle y la serialización JSON lo hacen arriesgado).
        // Como la app ya es autocontenida, un PublishTrimmed=true en el csproj recortaría también un `dotnet publish` o una
        // publicación desde Visual Studio, no solo el del script. Ninguna configuración puede activarlo.
        var csproj = XDocument.Parse(Leer("src", "Firmath.App.WinUI", "Firmath.App.WinUI.csproj"));
        var valores = csproj.Descendants("PublishTrimmed").Select(e => e.Value.Trim()).ToList();

        Assert.NotEmpty(valores);
        Assert.All(valores, v => Assert.Equal("false", v, ignoreCase: true));
    }

    [Fact]
    public void El_workflow_de_Windows_falla_si_el_MSIX_no_lleva_coreclr()
    {
        // Un MSIX sin runtime no debe publicarse: la comprobación del coreclr.dll corta el job con ::error:: y exit 1,
        // igual que la de Firmath.ShellExtension.dll justo encima. Un ::warning:: dejaría pasar el paquete.
        var workflow = Leer(".github", "workflows", "release-windows.yml");
        var bloque = Regex.Match(
            workflow,
            @"if \(\$archivos -notcontains 'coreclr\.dll'\) \{(?<cuerpo>[\s\S]*?)\n\s*\}").Groups["cuerpo"].Value;

        Assert.False(string.IsNullOrWhiteSpace(bloque), "No se encuentra la comprobación de coreclr.dll en el workflow.");
        Assert.Contains("::error::", bloque);
        Assert.Contains("exit 1", bloque);
        Assert.DoesNotContain("::warning::", bloque);
    }

    [Fact]
    public void El_script_de_publicacion_no_pasa_SelfContained_ni_RID_globales_a_dotnet_publish()
    {
        // El comentario del script dice que la app se publica autocontenida por su csproj. Un -p:SelfContained o un -r
        // globales llegarían a las librerías net11.0 y bajarían runtime packs que no hacen falta.
        var lineas = Leer("tools", "instalador-windows", "Publicar-FIRMATH.ps1").Split('\n');
        var inicio = Array.FindIndex(lineas, l => l.Contains("& dotnet publish", StringComparison.Ordinal));

        Assert.True(inicio >= 0, "No se encuentra la llamada a dotnet publish en el script.");

        var llamada = new List<string> { lineas[inicio] };
        for (var i = inicio; i < lineas.Length - 1 && lineas[i].TrimEnd().EndsWith('`'); i++)
        {
            llamada.Add(lineas[i + 1]);
        }

        var texto = string.Join('\n', llamada);
        Assert.DoesNotMatch(@"-p:SelfContained\b", texto);
        Assert.DoesNotMatch(@"\s-r(\s|:|=|""|$)", texto);
        Assert.DoesNotMatch(@"--runtime\b", texto);
        Assert.DoesNotMatch(@"-p:RuntimeIdentifier\b", texto);
        // El script sigue pasando PublishTrimmed=false aunque el csproj ya no lo active: es la segunda barrera.
        Assert.Contains("-p:PublishTrimmed=false", texto);
    }
}
