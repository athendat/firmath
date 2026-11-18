using System.Reflection;

using Firmath.Core;
using Firmath.Core.Pdf;
using Firmath.Pdf.MiPdf;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Pdf.Contract.Tests;

/// <summary>
/// Punto de partida de la batería de contrato (ADR 0003). La batería abstracta
/// contra cada motor llega con los tickets 02 a 05.
/// </summary>
public sealed class MotorMiPdfTests
{
    [Fact]
    public void Las_apps_obtienen_MiPdfEngine_al_registrar_ese_motor()
    {
        using var proveedor = new ServiceCollection()
            .AddFirmathPdf<MiPdfEngine>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });

        Assert.IsType<MiPdfEngine>(proveedor.GetRequiredService<IPdfEngine>());
    }

    [Fact]
    public void Ningun_tipo_de_miPDFlib_sale_del_proyecto_del_motor()
    {
        var ensamblado = typeof(MiPdfEngine).Assembly;
        var deMiPdfLib = ensamblado.GetReferencedAssemblies()
            .Where(r => r.Name!.StartsWith("miPDFlib", StringComparison.OrdinalIgnoreCase)
                     || r.Name!.StartsWith("MiPdf", StringComparison.OrdinalIgnoreCase) && r.Name != ensamblado.GetName().Name)
            .Select(r => r.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var expuestos = ensamblado.GetExportedTypes()
            .SelectMany(TiposVisibles)
            .Where(t => deMiPdfLib.Contains(t.Assembly.GetName().Name!))
            .ToList();

        Assert.Empty(expuestos);
    }

    private static IEnumerable<Type> TiposVisibles(Type tipo)
    {
        const BindingFlags visibles = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        if (tipo.BaseType is not null) yield return tipo.BaseType;
        foreach (var i in tipo.GetInterfaces()) yield return i;
        foreach (var m in tipo.GetMethods(visibles))
        {
            yield return m.ReturnType;
            foreach (var p in m.GetParameters()) yield return p.ParameterType;
        }
        foreach (var p in tipo.GetProperties(visibles)) yield return p.PropertyType;
        foreach (var f in tipo.GetFields(visibles)) yield return f.FieldType;
        foreach (var c in tipo.GetConstructors())
            foreach (var p in c.GetParameters()) yield return p.ParameterType;
    }
}
