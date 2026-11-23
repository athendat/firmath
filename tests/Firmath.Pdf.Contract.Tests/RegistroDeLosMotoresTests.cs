// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.Reflection;

using Firmath.Core;
using Firmath.Core.Pdf;
using Firmath.Pdf.IText;
using Firmath.Pdf.MiPdf;

using Microsoft.Extensions.DependencyInjection;

namespace Firmath.Pdf.Contract.Tests;

/// <summary>
/// El motor se elige al compilar con <c>AddFirmathPdf&lt;TMotor&gt;()</c> y ningún tipo de su biblioteca sale de su
/// proyecto (ADR 0003). Vale para los dos motores.
/// </summary>
public sealed class RegistroDeLosMotoresTests
{
    [Fact]
    public void Las_apps_obtienen_MiPdfEngine_al_registrar_ese_motor() => AssertRegistra<MiPdfEngine>();

    [Fact]
    public void Se_obtiene_ITextPdfEngine_al_registrar_ese_motor() => AssertRegistra<ITextPdfEngine>();

    [Fact]
    public void Ningun_tipo_de_miPDFlib_sale_del_proyecto_del_motor() =>
        Assert.Empty(TiposExpuestosDe(typeof(MiPdfEngine).Assembly, "miPDFlib", "MiPdf"));

    [Fact]
    public void Ningun_tipo_de_iText_ni_de_BouncyCastle_sale_del_proyecto_del_motor() =>
        Assert.Empty(TiposExpuestosDe(typeof(ITextPdfEngine).Assembly, "itext", "BouncyCastle"));

    private static void AssertRegistra<TMotor>() where TMotor : class, IPdfEngine
    {
        using var proveedor = new ServiceCollection()
            .AddFirmathPdf<TMotor>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });

        Assert.IsType<TMotor>(proveedor.GetRequiredService<IPdfEngine>());
    }

    /// <summary>Tipos públicos del motor que mencionan, en su superficie, ensamblados cuyo nombre empieza por algún prefijo.</summary>
    private static List<Type> TiposExpuestosDe(Assembly ensamblado, params string[] prefijos)
    {
        var deLaBiblioteca = ensamblado.GetReferencedAssemblies()
            .Where(r => r.Name != ensamblado.GetName().Name && prefijos.Any(p => r.Name!.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
            .Select(r => r.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.NotEmpty(deLaBiblioteca);

        return ensamblado.GetExportedTypes()
            .SelectMany(TiposVisibles)
            .Where(t => deLaBiblioteca.Contains(t.Assembly.GetName().Name!))
            .ToList();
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
