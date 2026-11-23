// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Firmath.Core.Verificacion;

namespace Firmath.Presentation.Verificar;

/// <summary>Una fila de Detalles técnicos: su etiqueta y su valor.</summary>
public sealed record DetalleTecnico(string Etiqueta, string Valor);

/// <summary>Una firma tal como la muestra Verificar: palabra, frase llana, metadatos y Detalles técnicos.</summary>
public sealed partial class FirmaDeVerificacion : ObservableObject
{
    internal FirmaDeVerificacion(
        EstadoDeFirma estado,
        bool puedeComprobarDeNuevo,
        string palabra,
        string numeracion,
        string frase,
        string metadatos,
        IReadOnlyList<DetalleTecnico> detalles,
        Func<Task> comprobarDeNuevo)
    {
        Estado = estado;
        PuedeComprobarDeNuevo = puedeComprobarDeNuevo;
        Palabra = palabra;
        Numeracion = numeracion;
        Frase = frase;
        Metadatos = metadatos;
        Detalles = detalles;
        ComprobarDeNuevoCommand = new AsyncRelayCommand(comprobarDeNuevo);
    }

    public EstadoDeFirma Estado { get; }

    /// <summary>Si la firma se muestra en verde (Válida).</summary>
    public bool EsValida => Estado == EstadoDeFirma.Valida;

    /// <summary>Si la firma se muestra en ámbar (No comprobada).</summary>
    public bool EsNoComprobada => Estado == EstadoDeFirma.NoComprobada;

    /// <summary>Si la firma se muestra en lacre (Documento modificado o No válida).</summary>
    public bool EsRechazada => Estado is EstadoDeFirma.DocumentoModificado or EstadoDeFirma.NoValida;

    public string Palabra { get; }

    /// <summary>"Firma 2 de 3 · página 4".</summary>
    public string Numeracion { get; }

    public string Frase { get; }

    public string Metadatos { get; }

    public IReadOnlyList<DetalleTecnico> Detalles { get; }

    /// <summary>"Comprobar de nuevo": solo cuando no se pudo consultar la revocación.</summary>
    public bool PuedeComprobarDeNuevo { get; }

    public string ComprobarDeNuevoTexto { get; } = Textos.Verificar_ComprobarDeNuevo;

    public IAsyncRelayCommand ComprobarDeNuevoCommand { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AlternarTexto))]
    private bool _detallesVisibles;

    /// <summary>"Detalles técnicos" u "Ocultar detalles técnicos".</summary>
    public string AlternarTexto => DetallesVisibles ? Textos.Verificar_OcultarDetalles : Textos.Verificar_Detalles;

    [RelayCommand]
    private void AlternarDetalles() => DetallesVisibles = !DetallesVisibles;
}
