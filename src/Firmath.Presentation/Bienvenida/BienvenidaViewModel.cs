// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using CommunityToolkit.Mvvm.Input;

using Firmath.Presentation.Importar;
using Firmath.Presentation.Inicio;
using Firmath.Presentation.Navegacion;

namespace Firmath.Presentation.Bienvenida;

/// <summary>
/// La Bienvenida: qué hace FIRMATH y qué hace falta. Solo se ve la primera vez. Puede recibir un
/// <see cref="PdfTrasLaPrimeraVez"/>, que pasa a Importar para seguir con él al terminar.
/// </summary>
public sealed partial class BienvenidaViewModel(INavigationService navegacion, ITextosDeBienvenida textos) : INavegable
{
    private PdfTrasLaPrimeraVez? _pdf;

    public string Etiqueta { get; } = Textos.Bienvenida_Etiqueta;

    public string Titulo { get; } = Textos.Bienvenida_Titulo;

    public string Cuerpo { get; } = textos.Cuerpo;

    public string QueNecesitas { get; } = Textos.Bienvenida_QueNecesitas;

    public string NecesitaCertificado { get; } = textos.NecesitaCertificado;

    public string NecesitaContrasena { get; } = Textos.Bienvenida_NecesitaContrasena;

    public string EmpezarTexto { get; } = Textos.Bienvenida_Empezar;

    public string Tiempo { get; } = Textos.Bienvenida_Tiempo;

    public string DocumentoTitulo { get; } = Textos.Bienvenida_DocumentoTitulo;

    public string DocumentoFirmante { get; } = Textos.Bienvenida_DocumentoFirmante;

    public string FirmaAccesible { get; } = Textos.Bienvenida_FirmaAccesible;

    public string SelloAccesible { get; } = Textos.Bienvenida_SelloAccesible;

    public string PieOffline { get; } = Textos.Bienvenida_PieOffline;

    /// <summary>El crédito «Desarrollado por Athendat», con el isotipo y el enlace a athendat.cu.</summary>
    public string PieDesarrollado { get; } = Textos.Bienvenida_PieDesarrollado;

    public string PieAthendat { get; } = Textos.Bienvenida_PieAthendat;

    public string PieAthendatAyuda { get; } = Textos.Bienvenida_PieAthendatAyuda;

    public Uri PieAthendatSitio { get; } = new(Textos.Bienvenida_PieAthendatSitio);

    /// <inheritdoc />
    public Task AlLlegarAsync(object? parametro)
    {
        _pdf = parametro as PdfTrasLaPrimeraVez;
        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task EmpezarAsync() => navegacion.NavigateTo<ImportarCertificadoViewModel>(_pdf);
}
