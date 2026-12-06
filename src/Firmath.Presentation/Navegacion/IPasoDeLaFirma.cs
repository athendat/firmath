// SPDX-License-Identifier: AGPL-3.0-only
// Copyright © 2026 ATHENDAT S.R.L.

using System.ComponentModel;

using CommunityToolkit.Mvvm.Input;

namespace Firmath.Presentation.Navegacion;

/// <summary>
/// Un paso del flujo de firma (Colocar o Confirmar). Es lo que necesita la franja de pasos fija de Windows, que se
/// queda en su sitio mientras debajo cambia el paso: qué paso es, qué documento se firma y cómo cancelar.
/// </summary>
public interface IPasoDeLaFirma : INotifyPropertyChanged
{
    /// <summary>El número del paso en la franja: 2 (Colocar) o 3 (Firmar). El 1 (Abrir) es la Mesa.</summary>
    int NumeroDePaso { get; }

    /// <summary>El nombre del PDF que se firma.</summary>
    string NombreDelDocumento { get; }

    /// <summary>Deja la firma y vuelve a la Mesa.</summary>
    IAsyncRelayCommand CancelarCommand { get; }
}

/// <summary>Cómo está un paso en la franja.</summary>
public enum EstadoDePaso
{
    Hecho,
    Actual,
    Pendiente,
}

/// <summary>Los textos de la franja de pasos: el nombre de cada paso, «Cancelar» y lo que oye el lector de pantalla.</summary>
public static class TextosDeLosPasos
{
    /// <summary>Cómo se anuncia el grupo de pasos.</summary>
    public static string Pasos => Textos.Colocar_Pasos;

    public static string Abrir => Textos.Colocar_PasoAbrir;

    public static string Colocar => Textos.Colocar_PasoColocar;

    public static string Firmar => Textos.Colocar_PasoFirmar;

    public static string Cancelar => Textos.Colocar_Cancelar;

    /// <summary>El nombre accesible de un paso: su nombre y, si no está pendiente, cómo está («Abrir, hecho»).</summary>
    public static string Accesible(string paso, EstadoDePaso estado) => estado switch
    {
        EstadoDePaso.Hecho => paso + Textos.Colocar_PasoHecho,
        EstadoDePaso.Actual => paso + Textos.Pasos_Actual,
        _ => paso,
    };
}
